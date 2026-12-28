using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using Random = System.Random;

namespace SeventhFloor
{
    /// <summary>Membangun Lantai 7 dari denah: dinding, ruangan, lampu, jalur Angel, kunci, dan koin.</summary>
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(NavMeshSurface), typeof(LightDistanceCuller), typeof(MapFog))]
    public class FloorBuilder : MonoBehaviour
    {
        public static FloorBuilder Instance { get; private set; }

        [Header("Potongan bangunan")]
        public GameObject wallPrefab;
        public GameObject postPrefab;
        public GameObject doorwayPrefab;
        public GameObject liftPrefab;
        public GameObject floorPrefab;
        public GameObject ceilingPrefab;
        public GameObject lampPrefab;
        public RoomContent[] roomPrefabs;

        [Header("Peta HP")]
        public GameObject mapCellPrefab;
        public GameObject mapWallPrefab;
        public Material mapRoomMaterial;
        public Material mapLobbyMaterial;
        public Material mapDoorMaterial;

        [Header("Benda")]
        public GameObject keyPrefab;
        public GameObject coinPrefab;
        public GameObject batteryPrefab;
        public GameObject notePrefab;

        [Header("Hiasan tanpa collider")]
        public GameObject[] wallDecor;
        public GameObject photoPrefab;
        [Tooltip("Puing di kaki dinding, muncul sesuai tahap kutukan")] public CurseProp[] rubble;
        [Tooltip("Rantai dari plafon")] public CurseProp chainPrefab;
        [Tooltip("Dipakai di lorong; ruangan membawa prefabnya sendiri")] public GameObject lockerPrefab;

        [Header("Perabot dinding")]
        public WallSet[] corridorSets;
        [Range(0, 1), Tooltip("Bagian dinding utuh yang diisi perabot")] public float roomFill = 0.92f;
        [Range(0, 1)] public float corridorFill = 0.42f;

        [Header("Penyetelan")]
        public bool buildOnAwake;
        public int coinCount = 20;
        public int lockerCount = 10;
        [Tooltip("Catatan ibu pada tiap percobaan")] public int noteCount = 4;
        [Tooltip("Bagian dari coinCount yang disimpan di dalam perabot")] public int coinsInFurniture = 5;
        [Tooltip("Jumlah koin yang tergeletak di lantai ruangan")] public int coinsInRooms = 6;
        [Tooltip("Satu lampu untuk tiap sekian sel lorong")] public int corridorLampEvery = 3;
        public float minAngelDistance = 15f;

        Transform content;
        NavMeshSurface surface;
        MapFog fog;
        /// <summary>Pintu menurut sisi sel; tiap pintu tercatat dari kedua sisinya.</summary>
        readonly Dictionary<(Vector2Int cell, Vector2Int dir), Door> doors = new Dictionary<(Vector2Int, Vector2Int), Door>();
        readonly List<Light> lamps = new List<Light>();
        /// <summary>Tinggi benda di tiap dinding; dinding yang tidak tercatat masih kosong.</summary>
        readonly Dictionary<(Vector2Int cell, Vector2Int dir), WallUse> walls = new Dictionary<(Vector2Int, Vector2Int), WallUse>();
        readonly List<Transform> lockers = new List<Transform>();
        readonly List<KeyItem> keys = new List<KeyItem>();
        readonly List<Searchable> furniture = new List<Searchable>();

        struct WallUse
        {
            public bool Tall;
            public float Depth;
        }

        public IReadOnlyList<Light> Lamps => lamps;
        /// <summary>Semua perabot yang bisa dibuka, termasuk yang di lorong.</summary>
        public IReadOnlyList<Searchable> Furniture => furniture;
        /// <summary>Kunci yang belum diambil.</summary>
        public IEnumerable<KeyItem> KeysLeft => keys.Where(k => k != null && k.CanInteract);
        /// <summary>Ruangan yang mendapat kunci pada putaran ini, termasuk yang sudah diambil.</summary>
        public IReadOnlyList<RoomType> KeyRooms { get; private set; } = new RoomType[0];
        public FloorLayout Layout { get; private set; }
        public bool IsReady { get; private set; }
        public Vector3 PlayerSpawn { get; private set; }
        public Quaternion PlayerSpawnRotation { get; private set; }
        public Vector3 AngelSpawn { get; private set; }

        void Awake()
        {
            Instance = this;
            if (buildOnAwake) Build(RunSession.Seed, RunSession.KeySeed, RunSession.LastKeySpots);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <param name="usedKeySpots">Titik kunci yang dihindari; isinya diganti dengan titik yang baru dipakai.</param>
        public void Build(int seed, int keySeed, ISet<string> usedKeySpots = null)
        {
            IsReady = false;
            Clear();
            walls.Clear();
            lockers.Clear();
            keys.Clear();
            furniture.Clear();
            doors.Clear();
            if (fog == null) fog = GetComponent<MapFog>();
            fog.Clear();
            Layout = FloorLayoutGenerator.Generate(seed);
            content = new GameObject("Isi Lantai").transform;
            content.SetParent(transform, false);

            BuildFloors();
            var rooms = BuildRooms();
            var liftEdge = BuildEdges(new Random(seed));
            PlaceLockers(rooms, new Random(unchecked(seed + 53)));
            var photoEdge = FurnishWalls(rooms, liftEdge, new Random(unchecked(seed + 37)));
            Decorate(liftEdge, photoEdge, new Random(unchecked(seed + 71)));
            BuildLamps();
            BakeNavMesh();
            ChooseSpawns(liftEdge);
            FillFurniture(keySeed, usedKeySpots);
            PlaceCoins(rooms, new Random(unchecked(keySeed + 17)));
            GetComponent<LightDistanceCuller>().SetLights(lamps);
            if (TryGetComponent<LampEffects>(out var effects)) effects.SetLamps(lamps);
            IsReady = true;
        }

        void Clear()
        {
            if (content == null) return;
            // Dinonaktifkan dulu karena Destroy baru berlaku di akhir frame dan bisa ikut masuk NavMesh.
            content.gameObject.SetActive(false);
            content.SetParent(null);
            Destroy(content.gameObject);
            content = null;
        }

        static IEnumerable<Vector2Int> AllCells()
        {
            for (int x = 0; x < FloorLayout.Size; x++)
                for (int y = 0; y < FloorLayout.Size; y++)
                    yield return new Vector2Int(x, y);
        }

        GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation) =>
            Instantiate(prefab, transform.TransformPoint(position), transform.rotation * rotation, content);

        RoomContent PrefabFor(RoomType type) => roomPrefabs.First(p => p.type == type);

        void BuildFloors()
        {
            foreach (var cell in AllCells())
            {
                var pos = Layout.CellCenter(cell);
                var floor = Spawn(floorPrefab, pos, Quaternion.identity);
                Spawn(ceilingPrefab, pos, Quaternion.identity);
                var room = Layout.RoomAt(cell);
                var mapCell = Spawn(mapCellPrefab, pos, Quaternion.identity);
                var tile = mapCell.GetComponentInChildren<Renderer>();
                if (room != null) tile.sharedMaterial = room.Value.Type == RoomType.Lobi ? mapLobbyMaterial : mapRoomMaterial;
                fog.Add(tile, cell, cell);
                if (room == null) continue;
                var material = PrefabFor(room.Value.Type).floorMaterial;
                if (material != null) floor.GetComponentInChildren<Renderer>().sharedMaterial = material;
            }
        }

        Dictionary<RoomType, RoomContent> BuildRooms()
        {
            var result = new Dictionary<RoomType, RoomContent>();
            foreach (var room in Layout.Rooms)
                result[room.Type] = Spawn(PrefabFor(room.Type).gameObject, Layout.AreaCenter(room.Area), Quaternion.identity)
                    .GetComponent<RoomContent>();
            return result;
        }

        (Vector2Int cell, Vector2Int dir) BuildEdges(Random rng)
        {
            var candidates = new List<(Vector2Int cell, Vector2Int dir)>();
            foreach (var cell in Layout.Room(RoomType.Lobi).Area.allPositionsWithin)
                foreach (var dir in FloorLayout.Directions)
                    if (!FloorLayout.InBounds(cell + dir)) candidates.Add((cell, dir));
            var lift = candidates[rng.Next(candidates.Count)];

            var posts = new HashSet<Vector2Int>();
            foreach (var cell in AllCells())
                foreach (var dir in FloorLayout.Directions)
                {
                    bool border = !FloorLayout.InBounds(cell + dir);
                    // Sisi dalam dimiliki dua sel, jadi cukup dibuat dari kanan dan atas.
                    if (!border && dir != Vector2Int.right && dir != Vector2Int.up) continue;
                    var type = Layout.GetEdge(cell, dir);
                    if (type == EdgeType.Open) continue;
                    var prefab = type == EdgeType.Door ? doorwayPrefab
                        : cell == lift.cell && dir == lift.dir ? liftPrefab : wallPrefab;
                    var outward = new Vector3(dir.x, 0, dir.y);
                    var position = Layout.CellCenter(cell) + outward * (FloorLayout.CellSize * 0.5f);
                    var built = Spawn(prefab, position, Quaternion.LookRotation(outward));
                    if (type == EdgeType.Door) doors[(cell, dir)] = doors[(cell + dir, -dir)] = built.GetComponentInChildren<Door>();
                    var line = Spawn(mapWallPrefab, position, Quaternion.LookRotation(outward)).GetComponentInChildren<Renderer>();
                    if (prefab != wallPrefab) line.sharedMaterial = mapDoorMaterial;
                    fog.Add(line, cell, cell + dir);
                    AddPosts(posts, cell, dir);
                }

            float half = FloorLayout.CellSize * 0.5f;
            foreach (var p in posts)
                Spawn(postPrefab, Layout.CellCenter(p) - new Vector3(half, 0, half), Quaternion.identity);
            return lift;
        }

        // Tiang mengisi celah sudut di kedua ujung dinding.
        static void AddPosts(HashSet<Vector2Int> posts, Vector2Int cell, Vector2Int dir)
        {
            var a = new Vector2Int(cell.x + (dir.x > 0 ? 1 : 0), cell.y + (dir.y > 0 ? 1 : 0));
            posts.Add(a);
            posts.Add(a + (dir.x != 0 ? Vector2Int.up : Vector2Int.right));
        }

        void BuildLamps()
        {
            lamps.Clear();
            foreach (var room in Layout.Rooms)
            {
                // Ruangan sepanjang tiga sel butuh dua lampu.
                var center = Layout.AreaCenter(room.Area);
                var along = room.Area.width >= room.Area.height ? Vector3.right : Vector3.forward;
                if (Mathf.Max(room.Area.width, room.Area.height) < 3) AddLamp(center);
                else { AddLamp(center - along * 3f); AddLamp(center + along * 3f); }
            }
            foreach (var cell in AllCells())
                if (Layout.RoomAt(cell) == null && (cell.x + cell.y * 2) % Mathf.Max(1, corridorLampEvery) == 0)
                    AddLamp(Layout.CellCenter(cell));
        }

        void AddLamp(Vector3 position) =>
            lamps.Add(Spawn(lampPrefab, position, Quaternion.identity).GetComponentInChildren<Light>());

        void BakeNavMesh()
        {
            Physics.SyncTransforms();
            if (surface == null) surface = GetComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
        }

        void ChooseSpawns((Vector2Int cell, Vector2Int dir) lift)
        {
            var inward = new Vector3(-lift.dir.x, 0, -lift.dir.y);
            PlayerSpawn = OnNavMesh(Layout.CellCenter(lift.cell));
            PlayerSpawnRotation = transform.rotation * Quaternion.LookRotation(inward);
            AngelSpawn = Layout.Rooms.Where(r => r.Type != RoomType.Lobi)
                .Select(r => OnNavMesh(Layout.CellCenter(r.Area.min)))
                .OrderByDescending(p => (p - PlayerSpawn).sqrMagnitude).First();
        }

        Vector3 OnNavMesh(Vector3 localPosition)
        {
            var world = transform.TransformPoint(localPosition);
            return NavMesh.SamplePosition(world, out var hit, 2f, NavMesh.AllAreas) ? hit.position : world;
        }

        /// <summary>
        /// Mengisi dinding tanpa pintu dengan perabot. Letak pintu berbeda di tiap denah,
        /// jadi ini tidak bisa dirancang di dalam prefab ruangan.
        /// </summary>
        /// <returns>Dinding ruang keluarga yang disisakan untuk foto ibu.</returns>
        (Vector2Int cell, Vector2Int dir) FurnishWalls(Dictionary<RoomType, RoomContent> rooms, (Vector2Int cell, Vector2Int dir) lift, Random rng)
        {
            (Vector2Int cell, Vector2Int dir) photo = default;
            foreach (var room in Layout.Rooms)
            {
                var edges = FreeWalls(c => room.Area.Contains(c), lift, rng);
                if (room.Type == RoomType.RuangKeluarga && edges.Count > 0) photo = edges[0];
                var sets = rooms[room.Type].wallSets;
                Fill(edges, sets, roomFill, room.Type == RoomType.RuangKeluarga, rng);
            }
            Fill(FreeWalls(c => Layout.RoomAt(c) == null, lift, rng), corridorSets, corridorFill, false, rng);
            return photo;
        }

        List<(Vector2Int cell, Vector2Int dir)> FreeWalls(System.Func<Vector2Int, bool> where, (Vector2Int, Vector2Int) lift, Random rng)
        {
            var edges = AllCells().Where(where).SelectMany(c => FloorLayout.Directions.Select(d => (cell: c, dir: d)))
                .Where(e => Layout.GetEdge(e.cell, e.dir) == EdgeType.Wall && !e.Equals(lift) && !walls.ContainsKey(e)).ToList();
            FloorLayoutGenerator.Shuffle(edges, rng);
            return edges;
        }

        void Fill(List<(Vector2Int cell, Vector2Int dir)> edges, WallSet[] sets, float share, bool firstMustBeLow, Random rng)
        {
            if (sets == null || sets.Length == 0) return;
            // Setiap set dipakai sekali dulu sebelum ada yang diulang.
            var deck = new List<WallSet>();
            for (int i = 0; i < edges.Count; i++)
            {
                bool low = firstMustBeLow && i == 0;
                if (!low && rng.NextDouble() >= share) continue;
                if (!deck.Any(s => !low || !s.Tall))
                {
                    var more = sets.ToList();
                    FloorLayoutGenerator.Shuffle(more, rng);
                    deck.AddRange(more);
                }
                var (cell, dir) = edges[i];
                var set = deck.FirstOrDefault(s => (!low || !s.Tall) && !BlocksLocker(cell, dir, s));
                if (set == null) continue;
                deck.Remove(set);
                Spawn(set.gameObject, WallFoot(cell, dir), Quaternion.LookRotation(new Vector3(-dir.x, 0, -dir.y)));
                walls[(cell, dir)] = new WallUse { Tall = set.Tall, Depth = set.depth };
            }
        }

        Vector3 WallFoot(Vector2Int cell, Vector2Int dir) =>
            Layout.CellCenter(cell) + new Vector3(dir.x, 0, dir.y) * (FloorLayout.CellSize * 0.5f - 0.1f);

        /// <summary>Tempat berdiri di depan loker harus tetap kosong.</summary>
        bool BlocksLocker(Vector2Int cell, Vector2Int dir, WallSet set)
        {
            const float body = 0.45f;
            var foot = WallFoot(cell, dir);
            var side = new Vector3(-dir.y, 0, dir.x);
            var inward = new Vector3(-dir.x, 0, -dir.y);
            foreach (var l in lockers)
                for (float d = 0.5f; d <= 1.3f; d += 0.4f)
                {
                    var p = transform.InverseTransformPoint(l.position + l.forward * d) - foot;
                    float across = Mathf.Abs(Vector3.Dot(p, side)), into = Vector3.Dot(p, inward);
                    if (across < set.width / 2 + body && into > -body && into < set.depth + body) return true;
                }
            return false;
        }

        /// <summary>Hiasan hanya di tengah dinding utuh yang tidak tertutup perabot tinggi.</summary>
        void Decorate((Vector2Int cell, Vector2Int dir) lift, (Vector2Int cell, Vector2Int dir) photoEdge, Random rng)
        {
            foreach (var cell in AllCells())
                foreach (var dir in FloorLayout.Directions)
                {
                    if (Layout.GetEdge(cell, dir) != EdgeType.Wall || cell == lift.cell && dir == lift.dir) continue;
                    var room = Layout.RoomAt(cell);
                    var outward = new Vector3(dir.x, 0, dir.y);
                    var side = new Vector3(-dir.y, 0, dir.x);
                    var wall = Layout.CellCenter(cell) + outward * (FloorLayout.CellSize * 0.5f - 0.11f);
                    var facing = Quaternion.LookRotation(-outward);
                    bool used = walls.TryGetValue((cell, dir), out var use);
                    if (room?.Type == RoomType.RuangKeluarga && photoEdge.Equals((cell, dir))) Spawn(photoPrefab, wall, facing);
                    else if (used && use.Tall) { }
                    else if (rng.NextDouble() < DecorChance(room))
                        Spawn(wallDecor[rng.Next(wallDecor.Length)], wall, facing);

                    if (rng.NextDouble() < 0.5)
                    {
                        var prop = Spawn(rubble[rng.Next(rubble.Length)].gameObject, wall - outward * use.Depth + side * ((float)rng.NextDouble() * 1.4f - 0.7f), facing).GetComponent<CurseProp>();
                        prop.minStage = 1 + rng.Next(3);
                        prop.transform.localScale = Vector3.one * (0.7f + (float)rng.NextDouble() * 0.6f);
                        prop.gameObject.SetActive(false);
                    }
                    if (rng.NextDouble() < 0.16)
                    {
                        var chain = Spawn(chainPrefab.gameObject, wall - outward * 0.45f + side * 1.2f + Vector3.up * 3f, Quaternion.Euler(0, rng.Next(360), 0));
                        chain.GetComponent<CurseProp>().minStage = 2 + rng.Next(2);
                        chain.SetActive(false);
                    }
                }
        }

        // Gudang, ruang listrik, dan kamar mandi jarang punya hiasan.
        static double DecorChance(RoomPlacement? room) => room == null ? 0.35
            : room.Value.Type == RoomType.Gudang || room.Value.Type == RoomType.RuangListrik || room.Value.Type == RoomType.KamarMandi ? 0.15 : 0.75;

        // Sebelum NavMesh dibuat, supaya jalur Angel memutari loker.
        void PlaceLockers(Dictionary<RoomType, RoomContent> rooms, Random rng)
        {
            var placed = new List<Vector3>();
            foreach (var room in rooms.Values)
                foreach (var spot in room.lockerSpots)
                {
                    lockers.Add(Instantiate(room.lockerPrefab, spot.position, spot.rotation, content).transform);
                    placed.Add(transform.InverseTransformPoint(spot.position));
                }

            var free = AllCells().Where(c => Layout.RoomAt(c) == null)
                .SelectMany(c => FloorLayout.Directions.Where(d => Layout.GetEdge(c, d) == EdgeType.Wall).Select(d => (c, d))).ToList();
            FloorLayoutGenerator.Shuffle(free, rng);
            while (placed.Count < lockerCount && free.Count > 0)
            {
                // Tersebar: pilih dinding yang paling jauh dari loker lain.
                var (cell, dir) = free.OrderByDescending(w => placed.Count == 0 ? 0
                    : placed.Min(p => (p - Layout.CellCenter(w.c)).sqrMagnitude)).First();
                var outward = new Vector3(dir.x, 0, dir.y);
                var position = Layout.CellCenter(cell) + outward * (FloorLayout.CellSize * 0.5f - 0.45f);
                lockers.Add(Spawn(lockerPrefab, position, Quaternion.LookRotation(-outward)).transform);
                walls[(cell, dir)] = new WallUse { Tall = true, Depth = 0.7f };
                placed.Add(position);
            }
        }

        /// <summary>Kunci, baterai, dan sebagian koin disimpan di dalam perabot.</summary>
        void FillFurniture(int keySeed, ISet<string> used)
        {
            var rng = new Random(keySeed);
            KeyRooms = KeyPlanner.Pick(Layout, keySeed);
            furniture.AddRange(content.GetComponentsInChildren<Searchable>());
            // Isinya dibagi per perabot, baru dipilih lacinya. Bufet berlaci banyak tidak lebih sering berisi daripada peti.
            var bodies = furniture.GroupBy(f => f.body).Select(g => g.ToList()).ToList();
            // Nama tetap untuk denah yang sama, supaya tempat kunci sebelumnya bisa dihindari.
            var names = new List<string>();
            foreach (var parts in bodies)
            {
                var room = Layout.RoomAt(FloorLayout.CellAt(transform.InverseTransformPoint(parts[0].body.position)))?.Type;
                foreach (var f in parts) f.Room = room;
                names.Add($"{room}:{bodies.Take(names.Count).Count(o => o[0].Room == room)}");
            }
            var avoid = used == null ? null : new HashSet<int>(Enumerable.Range(0, names.Count).Where(i => used.Contains(names[i])));
            var plan = LootPlanner.Plan(bodies.Select(b => b[0].Room).ToList(), KeyRooms, NoteLibrary.Pick(noteCount, RunSession.NotesFound, rng), RunSession.LoopRules.Batteries, coinsInFurniture, avoid, rng);
            used?.Clear();
            for (int i = 0; i < plan.Length; i++)
            {
                var parts = bodies[i];
                FloorLayoutGenerator.Shuffle(parts, rng);
                for (int n = 0; n < plan[i].Count; n++) Store(parts[n % parts.Count], plan[i][n], rng);
                if (plan[i].Contains(Loot.Key)) used?.Add(names[i]);
            }
        }

        void Store(Searchable place, Loot kind, Random rng)
        {
            var prefab = kind == Loot.Key ? keyPrefab : kind == Loot.Battery ? batteryPrefab : kind == Loot.Note ? notePrefab : coinPrefab;
            var item = Instantiate(prefab, content);
            if (item.TryGetComponent<KeyItem>(out var key))
            {
                key.Room = place.Room.Value;
                keys.Add(key);
            }
            if (item.TryGetComponent<NoteItem>(out var note)) note.Room = place.Room.Value;
            place.Put(item, rng);
        }

        void PlaceCoins(Dictionary<RoomType, RoomContent> rooms, Random rng)
        {
            var roomSpots = rooms.Values.SelectMany(r => r.coinSpots).Select(t => t.position).ToList();
            var corridorSpots = AllCells().Where(c => Layout.RoomAt(c) == null)
                .Select(c => transform.TransformPoint(Layout.CellCenter(c))).ToList();
            FloorLayoutGenerator.Shuffle(roomSpots, rng);
            FloorLayoutGenerator.Shuffle(corridorSpots, rng);
            int loose = coinCount - coinsInFurniture, inRooms = Mathf.Min(coinsInRooms, roomSpots.Count, loose);
            foreach (var p in roomSpots.Take(inRooms).Concat(corridorSpots.Take(loose - inRooms)))
                Instantiate(coinPrefab, p, Quaternion.identity, content);
        }

        /// <summary>Apakah pintu di sisi sel ini terbuka.</summary>
        public bool IsDoorOpen(Vector2Int cell, Vector2Int dir) => doors.TryGetValue((cell, dir), out var door) && door != null && door.IsOpen;

        public Vector3 NearestWalkable(Vector3 position) =>
            NavMesh.SamplePosition(position, out var hit, 3f, NavMesh.AllAreas) ? hit.position : position;

        /// <summary>Titik di salah satu ruangan. Sepertiganya dipilih dari ruangan dekat pemain supaya patroli tetap terasa.</summary>
        public Vector3 PatrolPoint(Vector3 playerPosition)
        {
            var rooms = Layout.Rooms.Where(r => r.Type != RoomType.Lobi)
                .OrderBy(r => (transform.TransformPoint(Layout.AreaCenter(r.Area)) - playerPosition).sqrMagnitude).ToList();
            int choices = UnityEngine.Random.value < 0.33f ? Mathf.Min(3, rooms.Count) : rooms.Count;
            var area = rooms[UnityEngine.Random.Range(0, choices)].Area;
            var cell = new Vector2Int(UnityEngine.Random.Range(area.xMin, area.xMax), UnityEngine.Random.Range(area.yMin, area.yMax));
            return OnNavMesh(Layout.CellCenter(cell));
        }

        /// <summary>Titik di sekitar yang bisa dicapai tanpa memutar jauh.</summary>
        public Vector3 RandomPointNear(Vector3 center, float radius)
        {
            var path = new NavMeshPath();
            for (int i = 0; i < 8; i++)
            {
                var offset = UnityEngine.Random.insideUnitCircle * radius;
                if (offset.magnitude < radius * 0.3f) continue;
                if (!NavMesh.SamplePosition(center + new Vector3(offset.x, 0, offset.y), out var hit, 1f, NavMesh.AllAreas)) continue;
                if (!NavMesh.CalculatePath(NearestWalkable(center), hit.position, NavMesh.AllAreas, path)
                    || path.status != NavMeshPathStatus.PathComplete) continue;
                float length = 0;
                for (int k = 1; k < path.corners.Length; k++) length += Vector3.Distance(path.corners[k - 1], path.corners[k]);
                if (length <= radius * 2.5f) return hit.position;
            }
            return NearestWalkable(center);
        }

        /// <summary>Titik di lantai yang jauh dan tidak terlihat dari mata pemain.</summary>
        public Vector3 FarPointFrom(Vector3 eye)
        {
            var position = new Vector3(eye.x, 0, eye.z);
            var points = AllCells().Select(c => OnNavMesh(Layout.CellCenter(c)))
                .Where(p => Vector3.Distance(p, position) >= minAngelDistance).ToList();
            var hidden = points.Where(p => Covered(eye, p, 0.4f) && Covered(eye, p, 1.1f) && Covered(eye, p, 1.8f)).ToList();
            if (hidden.Count > 0) return hidden[UnityEngine.Random.Range(0, hidden.Count)];
            return points.OrderByDescending(p => Vector3.Distance(p, position)).First();
        }

        static bool Covered(Vector3 eye, Vector3 floor, float height) =>
            Physics.Linecast(eye, floor + Vector3.up * height, ~0, QueryTriggerInteraction.Ignore);
    }
}
