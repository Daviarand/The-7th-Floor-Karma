using System;
using System.Collections.Generic;
using System.Linq;
using SeventhFloor;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

// Aturan perabot tetap: minimal 1,2 m dari tengah sisi tiap sel tepi, karena pintu bisa muncul di sana.
// Di sepanjang dinding berarti hanya sudut (0,8 m) dan sambungan antar sel (+-0,8 m) yang boleh dipakai.
// Tengah dinding yang ternyata tidak berpintu diisi FloorBuilder dengan set dari Floor7Setup.Sets.cs.
public static partial class Floor7Setup
{
    partial class RoomSketch
    {
        public readonly List<Transform> Coins = new List<Transform>();
        public readonly List<Transform> Lockers = new List<Transform>();
        readonly Transform root, furniture;

        readonly bool againstWall;

        /// <param name="againstWall">Set dinding: benda tidak boleh menembus dinding di Z = 0.</param>
        public RoomSketch(Transform root, bool againstWall = false)
        {
            this.againstWall = againstWall;
            this.root = root;
            furniture = Group(root, "Perabot");
            // Bagian atas perabot tidak boleh menjadi jalur Angel.
            var mod = furniture.gameObject.AddComponent<NavMeshModifier>();
            mod.overrideArea = true;
            mod.area = 1;
        }

        /// <summary>Semua benda dari model beserta kotak padatnya, bila ada.</summary>
        readonly List<(Transform thing, GameObject box)> placed = new List<(Transform, GameObject)>();
        bool hanging;

        void Remember(Transform thing, GameObject box)
        {
            if (hanging) thing.name += " (gantung)";
            placed.Add((thing, box));
        }

        /// <summary>Benda yang memang menempel di dinding, jadi tidak diturunkan oleh Settle.</summary>
        public void Hang(Action place)
        {
            hanging = true;
            place();
            hanging = false;
        }

        /// <summary>
        /// Menurunkan setiap benda sampai menyentuh perabot, papan rak, atau lantai di bawahnya, mulai dari yang
        /// terbawah. Tinggi yang diketik di denah ruangan jadi cukup kira-kira.
        /// </summary>
        public void Settle()
        {
            var probes = placed.SelectMany(p => p.thing.GetComponentsInChildren<MeshFilter>().Where(f => f.GetComponent<MeshRenderer>() != null).Select(f => (p.thing, mesh: Probe(f)))).ToList();
            foreach (var (thing, box) in placed.Where(p => p.thing.localPosition.y > 0.003f && !p.thing.name.EndsWith("(gantung)")).OrderBy(p => p.thing.localPosition.y).ToList())
            {
                var points = thing.GetComponentsInChildren<MeshFilter>().SelectMany(f => f.sharedMesh.vertices.Select(f.transform.TransformPoint)).ToArray();
                float bottom = points.Min(p => p.y);
                var feet = points.Where(p => p.y < bottom + 0.012f).ToArray();
                Physics.SyncTransforms();
                const float Lift = 0.05f;
                var under = new List<float>();
                for (int i = 0, step = Mathf.Max(1, feet.Length / 150); i < feet.Length; i += step)
                {
                    var ray = new Ray(new Vector3(feet[i].x, bottom + Lift, feet[i].z), Vector3.down);
                    float best = 0f;
                    foreach (var (area, top) in rugs) if (area.Contains(new Vector2(feet[i].x, feet[i].z))) best = top;
                    foreach (var (of, mesh) in probes)
                        if (of != thing && mesh.bounds.min.y < bottom + Lift && mesh.Raycast(ray, out var hit, bottom + Lift)) best = Mathf.Max(best, hit.point.y);
                    under.Add(best);
                }
                under.Sort();
                // Beberapa titik boleh meleset, misalnya mengenai tepi benda di sebelahnya. Diangkat hanya bila sebagian besar alasnya terbenam.
                float highest = under[Mathf.FloorToInt((under.Count - 1) * 0.92f)], middle = under[under.Count / 2];
                float move = highest <= bottom ? highest - bottom : Mathf.Max(0f, middle - bottom);
                // Lembaran kertas sengaja ditumpuk berselisih tipis supaya tidak berkedip, jadi selisihnya dipertahankan.
                bool sheet = points.Max(p => p.y) - bottom < 0.005f;
                if (sheet) move = move < -0.012f ? move + 0.002f : move > 0f && bottom < 0.02f ? middle : 0f;
                if (Mathf.Abs(move) < 0.0015f) continue;
                if (move < -0.35f) Debug.LogError($"Floor7: {root.name}/{thing.name} tidak punya tumpuan, {-move * 100:F0} cm di atas permukaan terdekat");
                else if (Mathf.Abs(move) > 0.02f) Debug.Log($"Floor7: {root.name}/{thing.name} digeser {move * 100:F1} cm ke tumpuannya");
                thing.position += Vector3.up * move;
                if (box != null) box.transform.position += Vector3.up * move;
            }
            foreach (var (_, mesh) in probes) UnityEngine.Object.DestroyImmediate(mesh);
        }

        /// <summary>Ukuran sebenarnya dari benda yang terakhir diletakkan.</summary>
        public Bounds Extent() => LocalBounds(placed[placed.Count - 1].thing.gameObject, root);

        /// <summary>y adalah tinggi alas benda, bukan tengahnya.</summary>
        public void Add(string name, float x, float y, float z, float w, float h, float d, Material m) =>
            Box(furniture, name, new Vector3(x, y + h / 2, z), new Vector3(w, h, d), m);

        /// <summary>
        /// Perabot dari model. w, h, d adalah ukuran collider; model dipaskan ke sana,
        /// dan tingginya boleh sampai top (misalnya sandaran kursi).
        /// </summary>
        public void Put(string model, float x, float y, float z, float w, float h, float d, float yaw = 0f, float top = 0f, bool solid = true)
        {
            var box = Box(furniture, model, new Vector3(x, y + h / 2, z), new Vector3(w, h, d), DarkWood);
            if (!solid) UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>());
            var holder = Group(root, model + " (model)", new Vector3(x, y, z));
            var body = Group(holder, "Putar");
            body.localRotation = Quaternion.Euler(0, yaw, 0);
            bool custom = AssetDatabase.LoadAssetAtPath<GameObject>($"{Floor7Art.Root}/Custom/{model}.fbx") != null;
            var go = custom ? Whole(model, body) : null;
            if (!custom)
            {
                var prefab = Floor7Art.Model(model);
                // Tanpa model, kotaknya dibiarkan terlihat supaya tidak ada penghalang gaib.
                if (prefab == null) { UnityEngine.Object.DestroyImmediate(holder.gameObject); return; }
                go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, body);
            }
            Hidden(box);
            var b = LocalBounds(go, holder);
            float max = Mathf.Max(top, h);
            float fit = Mathf.Min(w / b.size.x, max / b.size.y, d / b.size.z);
            if (solid && Openings.ContainsKey(model))
            {
                // Skala seragam supaya isinya tidak ikut gepeng; punggung perabotnya tetap merapat ke belakang.
                holder.localScale = Vector3.one * fit;
                var back = Quaternion.Euler(0, yaw, 0) * Vector3.back;
                holder.localPosition += new Vector3(back.x * (w - b.size.x * fit), 0, back.z * (d - b.size.z * fit)) / 2;
            }
            // Sedikit peregangan per sumbu boleh, supaya model mengisi collidernya.
            else holder.localScale = new Vector3(
                Mathf.Min(w / b.size.x, fit * 1.2f), Mathf.Min(max / b.size.y, fit * 1.2f), Mathf.Min(d / b.size.z, fit * 1.2f));
            body.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            Remember(holder, solid ? box : null);
            if (solid) MakeSearchable(model, holder, go, box);
        }

        /// <summary>Hiasan kecil tanpa collider.</summary>
        public void Decor(string model, float x, float y, float z, float w, float h, float d, float yaw = 0f) => Put(model, x, y, z, w, h, d, yaw, 0f, false);

        static Bounds LocalBounds(GameObject go, Transform space)
        {
            var filters = go.GetComponentsInChildren<MeshFilter>();
            bool first = true;
            Bounds b = default;
            foreach (var f in filters)
            {
                var m = space.worldToLocalMatrix * f.transform.localToWorldMatrix;
                var mb = f.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var p = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                    if (first) { b = new Bounds(p, Vector3.zero); first = false; }
                    else b.Encapsulate(p);
                }
            }
            return b;
        }

        /// <summary>Karpet dan sejenisnya: terlihat, tapi tidak menghalangi jalan.</summary>
        public void Flat(string name, float x, float z, float w, float d, Material m)
        {
            var go = Box(root, name, new Vector3(x, 0.01f, z), new Vector3(w, 0.02f, d), m);
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            rugs.Add((new Rect(x - w / 2, z - d / 2, w, d), 0.02f));
        }

        readonly List<(Rect area, float top)> rugs = new List<(Rect, float)>();

        /// <summary>Tempat koin, dinaikkan ke atas karpet bila ada.</summary>
        public Transform[] CoinSpots()
        {
            foreach (var t in Coins)
                foreach (var (area, top) in rugs)
                    if (area.Contains(new Vector2(t.localPosition.x, t.localPosition.z))) t.localPosition = new Vector3(t.localPosition.x, top, t.localPosition.z);
            return Coins.ToArray();
        }

        /// <param name="facing">Arah depan pintu dalam derajat: 0 ke +Z, 180 ke -Z.</param>
        public void Locker(float x, float z, float facing)
        {
            var spot = Group(root, $"Titik Loker {Lockers.Count + 1}", new Vector3(x, 0, z));
            spot.localRotation = Quaternion.Euler(0, facing, 0);
            Lockers.Add(spot);
        }

        public void Coin(float x, float z) => Coins.Add(Group(root, $"Titik Koin {Coins.Count + 1}", new Vector3(x, 0, z)));
    }

    static RoomContent[] CreateRooms(GameObject locker, GameObject wardrobe)
    {
        Material Floor(string name, string surface, float r, float g, float b, float meter) =>
            Floor7Art.Surface("Lantai" + name, surface, new Color(r, g, b), meter, true, "cobblestone_floor_08");
        var kayu = Floor("Kayu", "wood_floor_worn", 0.62f, 0.55f, 0.5f, 2f);
        var laminasi = Floor("Laminasi", "laminate_floor_02", 0.6f, 0.52f, 0.46f, 2f);
        var dapur = Floor("Dapur", "floor_tiles_06", 0.9f, 0.88f, 0.82f, 1.6f);
        var keramik = Floor("Keramik", "worn_tile_floor", 1f, 1f, 1f, 1.6f);
        var beton = Floor("Beton", "concrete_floor_worn_001", 0.8f, 0.8f, 0.82f, 2.5f);
        return new[]
        {
            Room(RoomType.Lobi, Floor("Lobi", "dirty_carpet", 1f, 0.5f, 0.46f, 2f), locker, Lobby),
            Room(RoomType.KamarAnak, kayu, wardrobe, ChildRoom),
            Room(RoomType.KamarOrangTua, kayu, wardrobe, ParentsRoom),
            Room(RoomType.Dapur, dapur, locker, Kitchen),
            Room(RoomType.RuangKeluarga, laminasi, wardrobe, LivingRoom),
            Room(RoomType.KamarMandi, keramik, locker, Bathroom),
            Room(RoomType.Gudang, beton, locker, Storage),
            Room(RoomType.RuangListrik, beton, locker, Electrical),
        };
    }

    static RoomContent Room(RoomType type, Material floor, GameObject locker, Action<RoomSketch> furnish) =>
        SavePart($"Ruang {type}", root =>
        {
            var sketch = new RoomSketch(root);
            furnish(sketch);
            sketch.Settle();
            var c = root.gameObject.AddComponent<RoomContent>();
            c.type = type;
            c.floorMaterial = floor;
            c.lockerSpots = sketch.Lockers.ToArray();
            c.lockerPrefab = locker;
            c.coinSpots = sketch.CoinSpots();
            c.wallSets = SetsFor(type);
        }).GetComponent<RoomContent>();

    // 8 x 8 m
    static void Lobby(RoomSketch r)
    {
        r.Put("metal_office_desk", 0, 0, 0, 1.6f, 0.78f, 0.75f, 180);
        r.Put("potted_plant_04", -3.5f, 0, 3.5f, 0.6f, 0.95f, 0.6f);
        r.Put("Ottoman_01", 3.5f, 0, -3.5f, 0.75f, 0.5f, 0.6f);
        r.Decor("standing_picture_frame_01", 0.5f, 0.78f, 0.1f, 0.2f, 0.25f, 0.12f, 160);
        r.Small("clipboard", -0.35f, 0.78f, 0.05f, 200); r.Small("office_notepads#stack", 0.05f, 0.78f, -0.1f, 180, 0.6f); r.Small("vintage_telephone_wall_clock", -0.6f, 0.78f, -0.05f, 180, 0.6f);
        r.Real("painted_wooden_chair_02", 0.1f, 0, 0.85f, 190, 0.8f);
        r.Real("sofa_02", 0, 0, 3.42f, 180, 0.88f);
        r.Real("GothicCommode_01", 3.55f, 0, 0, 270); r.Small("antique_ceramic_vase_01", 3.55f, 1.21f, 0, 0);
        r.Real("chinese_screen_panels", -3.5f, 0, 0, 90);
        r.Real("WetFloorSign_01", -3.4f, 0, -3.4f, 40); r.Real("wooden_bucket_02", -3.6f, 0, -3.05f, 0, 0.7f);
        r.Real("painted_wooden_bench", 0, 0, -3.6f);
        r.Papers(-1.1f, 1.1f, 3);
        float meja = r.Real("chinese_tea_table", 0, 0, 2.35f, 0, 0.85f); r.Small("office_notepads#a4_b", -0.12f, meja, 2.3f, 25); r.Small("ceramic_vase_03", 0.2f, meja, 2.45f);
        r.Flat("Karpet", 0, 2.6f, 3f, 1.9f, Floor7Art.Surface("Karpet", "floral_jacquard", new Color(0.5f, 0.24f, 0.22f), 1f, true));
    }

    // 8 x 8 m
    static void ChildRoom(RoomSketch r)
    {
        r.Put("kasur", 0, 0, 2.85f, 1.2f, 0.55f, 2.1f, 180, 1f);
        r.Put("painted_wooden_cabinet_02", -3.5f, 0, 3.5f, 0.75f, 1.95f, 0.6f, 180);
        r.Put("SchoolDesk_01", 0, 0, -3.5f, 0.95f, 0.82f, 0.7f);
        r.Put("SchoolChair_01", 0, 0, -2.85f, 0.45f, 0.45f, 0.5f, 180, 0.95f);
        r.Put("wooden_crate_02", 3.5f, 0, -3.5f, 0.75f, 0.4f, 0.45f);
        r.Decor("rubber_duck_toy", 3.05f, 0, -3.0f, 0.2f, 0.28f, 0.28f, 30);
        r.Flat("Karpet", 0, 0, 2.6f, 1.9f, Floor7Art.Surface("KarpetAnak", "gingham_check", new Color(0.55f, 0.62f, 0.72f), 1.2f, true));
        r.Real("painted_wooden_cabinet", -3.6f, 0, 0, 90, 0.85f); r.Small("alarm_clock_01", -3.6f, 1.0f, 0.2f, 100); r.Small("Ukulele_01", -3.62f, 1.0f, -0.25f, 90);
        r.Real("painted_wooden_shelves", 3.7f, 0, 0, 270); r.Small("carved_wooden_elephant", 3.68f, 0.8f, 0, 250, 1.3f);
        r.Real("football#inflated", 0.7f, 0, 0.45f); r.Small("carved_wooden_elephant", -0.3f, 0.02f, 0.3f, 60, 1.6f); r.Small("rubber_duck_toy", -0.7f, 0.02f, -0.35f, 130);
        r.Small("throw_pillows_01", 0.25f, 0.02f, -0.55f, 160, 0.8f); r.Small("cassette_player", 0.35f, 0.02f, 0.1f, 40, 1.1f);
        r.Drawing(1, -0.1f, 0.026f, -0.1f, 20, true); r.Drawing(3, -0.55f, 0.026f, 0.1f, -35, true); r.Drawing(2, 0.95f, 0.026f, -0.2f, 70, true);
        r.Small("alarm_clock_01", -0.3f, 0.82f, -3.6f, 10, 0.9f); r.Drawing(0, -0.12f, 0.826f, -3.4f, -15, true);
        r.Locker(3.5f, 3.5f, 180);
        r.Coin(1.5f, 1.2f); r.Coin(-1.8f, -1.5f);
    }

    // 12 x 8 m
    static void ParentsRoom(RoomSketch r)
    {
        r.Put("GothicBed_01", 2, 0, 2.8f, 1.6f, 0.6f, 2.15f, 180, 1.6f);
        r.Put("GothicCabinet_01", -2, 0, 3.45f, 1.5f, 2.2f, 0.8f, 180);
        r.Put("chinese_console_table", -2, 0, -3.65f, 1.4f, 0.75f, 0.4f);
        r.Hang(() => r.Decor("ornate_mirror_01", -2, 1.0f, -3.86f, 0.7f, 1f, 0.05f));
        r.Put("painted_wooden_nightstand", 5.5f, 0, 3.5f, 0.6f, 0.66f, 0.5f, 180);
        r.Put("vintage_grandfather_clock_01", -5.5f, 0, 3.6f, 0.62f, 2.15f, 0.42f, 180);
        r.Decor("brass_candleholders", -2.45f, 0.75f, -3.65f, 0.35f, 0.4f, 0.3f);
        r.Flat("Karpet", 0, 0, 3f, 2f, Floor7Art.Surface("Karpet", "floral_jacquard", new Color(0.5f, 0.24f, 0.22f), 1f, true));
        r.Real("ArmChair_01", 0.75f, 0, 0.35f, 200); r.Real("chinese_tea_table", -0.5f, 0, 0.1f, 0, 0.9f);
        r.Small("jug_01", -0.6f, 0.45f, 0.2f, 60); r.Small("wooden_bowl_02", -0.35f, 0.45f, 0, 0, 1.2f);
        r.Real("Rockingchair_01", 5.3f, 0, 0, 250); r.Real("wicker_basket_02", 5.5f, 0, 0.75f, 20, 1.2f);
        r.Real("GothicCommode_01", -5.55f, 0, 0, 90); r.Small("standing_picture_frame_01", -5.55f, 1.21f, 0.3f, 70); r.OilLamp(-5.55f, 1.21f, -0.25f);
        r.Real("painted_wooden_bench", 2, 0, -3.6f); r.Small("throw_pillows_01", 2, 0.66f, -3.62f, 0, 0.75f);
        r.Real("vintage_suitcase#_02", -5.4f, 0, -3.5f, 40, 0.9f);
        r.Locker(5.5f, -3.5f, 0);
        r.Coin(0, -1.3f); r.Coin(-4f, 0);
    }

    // 8 x 8 m
    static void Kitchen(RoomSketch r)
    {
        r.Put("kulkas", -3.5f, 0, 3.5f, 0.75f, 1.9f, 0.75f, 180);
        r.Put("electric_stove", 0, 0, 3.55f, 0.62f, 0.9f, 0.65f, 180);
        r.Decor("brass_pot_01", 0.12f, 0.9f, 3.6f, 0.27f, 0.26f, 0.27f);
        r.Put("wastafel_dapur", 3.5f, 0, 3.5f, 0.75f, 0.88f, 0.74f, 180, 1.13f);
        r.Put("dining_table", 0, 0, -0.3f, 1.8f, 0.78f, 1.1f);
        r.Put("painted_wooden_chair_02", -1.25f, 0, -0.3f, 0.45f, 0.45f, 0.45f, 90, 1f);
        r.Put("painted_wooden_chair_02", 1.25f, 0, -0.3f, 0.45f, 0.45f, 0.45f, 250, 1f);
        r.Put("painted_wooden_cabinet", -3.55f, 0, -3.6f, 0.7f, 0.95f, 0.5f);
        r.Decor("wooden_bucket_02", 0.75f, 0, 3.7f, 0.35f, 0.28f, 0.35f);
        r.Real("plastic_monobloc_chair_01", 0.3f, 0, 0.72f, 170); r.Real("plastic_monobloc_chair_01", -0.2f, 0, -1.4f, 20);
        r.Small("wooden_bowl_02", -0.55f, 0.79f, -0.2f, 0, 1.5f); r.Small("jug_01", -0.25f, 0.79f, -0.45f, 50); r.Small("wooden_candlestick", 0.05f, 0.79f, -0.25f); r.Small("wooden_cutting_board", -0.6f, 0.79f, -0.6f, 20, 0.8f); r.Lie("fish_knife", -0.6f, 0.825f, -0.6f, 60);
        r.Real("painted_wooden_cabinet", 0, 0, -3.6f, 0, 0.88f); r.Small("vintage_electric_kettle", -0.3f, 1.04f, -3.6f, 30); r.Small("pot_enamel_01", 0.25f, 1.04f, -3.6f, -20);
        r.Real("small_lpg_tank", -3.6f, 0, 0.3f, 0); r.Real("plastic_bottle_gallon", -3.65f, 0, -0.1f, 80, 1.4f); r.Real("plastic_bottle_gallon", -3.6f, 0, -0.42f, 100, 1.4f);
        float dapurMeja = r.Real("painted_wooden_nightstand", 3.6f, 0, 0, 270, 1.2f); r.Small("brass_pot_02", 3.6f, dapurMeja, 0, 40); r.Real("trashbag", 3.5f, 0, 0.62f, 0, 0.7f);
        r.Small("brass_pan_01", -0.15f, 0.9f, 3.45f, 190); r.Small("russian_food_cans_01", -3.55f, 0.96f, -3.6f, 10, 1.2f);
        r.Locker(3.5f, -3.5f, 0);
        r.Coin(2.2f, 1.6f); r.Coin(-2f, -2f);
    }

    // 12 x 12 m
    static void LivingRoom(RoomSketch r)
    {
        r.Flat("Karpet", 0, 0, 4f, 3.4f, Floor7Art.Surface("Karpet", "floral_jacquard", new Color(0.5f, 0.24f, 0.22f), 1f, true));
        r.Put("Sofa_01", 0, 0, -1.75f, 2.2f, 0.5f, 0.95f, 0, 1.05f);
        r.Put("CoffeeTable_01", 0, 0, 0, 1.2f, 0.42f, 0.75f);
        r.Put("modern_wooden_cabinet", 0, 0, 2.1f, 1.8f, 0.5f, 0.5f, 180);
        r.Put("Television_01", 0, 0.5f, 2.1f, 0.75f, 0.58f, 0.5f, 180);
        r.Put("wooden_bookshelf_worn", -2, 0, 5.6f, 1.4f, 2.05f, 0.55f, 180);
        var papan = r.Levels();
        r.Papers(3f, 1.5f, 9, 4);
        foreach (var (bx, i) in new[] { (-1.7f, 1), (-2.3f, 2), (-1.75f, 3), (-2.25f, 4) })
            r.Decor("buku", bx, papan[i], 5.6f, 0.58f, 0.25f, 0.17f, 180);
        r.Put("chinese_cabinet", 2, 0, -5.6f, 0.95f, 2f, 0.45f);
        r.Put("vintage_wooden_drawer_01", 5.5f, 0, -2, 0.75f, 0.85f, 1.3f, 270);
        r.Put("small_wooden_table_01", -5.45f, 0, -5.55f, 0.75f, 0.5f, 0.45f);
        r.Real("GreenChair_01", 1.75f, 0, -0.3f, 285); r.Real("ArmChair_01", -1.75f, 0, -0.2f, 70); r.Small("throw_pillows_01#pillow01", -0.6f, 0.5f, -1.7f, 0, 0.6f);
        r.Small("cassette_player", -0.35f, 0.42f, 0.1f, 40); r.Small("sungka_board", 0.05f, 0.42f, -0.18f, 80, 0.9f); r.Small("office_notepads#a4_a", 0.6f, 0.022f, 0.8f, 10);
        r.Screen(0, 0.5f, 2.1f);
        r.Real("round_wooden_table_02", -3.1f, 0, 3.2f); r.Real("painted_wooden_chair_02", -3.95f, 0, 3.3f, 85, 0.8f); r.Real("painted_wooden_chair_02", -2.95f, 0, 4.1f, 190, 0.8f); r.Real("painted_wooden_chair_02", -2.3f, 0, 2.75f, 300, 0.8f);
        r.Small("brass_candleholders#02", -3.1f, 0.75f, 3.2f); r.Small("wooden_bowl_02", -3.35f, 0.75f, 3.3f, 0, 1.3f); r.Small("jug_01", -2.85f, 0.75f, 3.05f, 20);
        r.Real("Rockingchair_01", 3.2f, 0, -4.15f, 320); r.Real("wicker_basket_02", 2.5f, 0, -4.2f, 0, 1.2f);
        r.Real("sofa_02", 5.45f, 0, 2, 270, 0.88f); r.Real("ClassicConsole_01", 2, 0, 5.6f, 180, 0.95f); r.Small("antique_ceramic_vase_01", 2.4f, 0.9f, 5.6f); r.OilLamp(1.6f, 0.9f, 5.58f);
        r.Real("GothicCommode_01", -5.6f, 0, -2, 90); r.Small("boombox", -5.6f, 1.21f, -2, 95, 0.9f);
        r.Real("chinese_console_table", -5.7f, 0, 2, 90, 0.9f); r.Small("concrete_cat_statue", -5.7f, 0.6f, 2.3f, 70); r.Small("brass_vase_02", -5.7f, 0.6f, 1.6f, 0, 0.8f);
        r.Real("painted_wooden_bench", -2, 0, -5.6f); r.Real("potted_plant_04", 5.4f, 0, -5.4f, 0, 2.6f);
        r.Locker(5.5f, 5.5f, 180);
        r.Coin(3, 2.5f); r.Coin(-3.2f, 1); r.Coin(3, -3);
    }

    // 4 x 8 m
    static void Bathroom(RoomSketch r)
    {
        r.Put("bak_mandi", -1.45f, 0, 0, 0.8f, 0.55f, 1.5f, 0, 0.8f);
        r.Put("kloset", 1.55f, 0, 3.5f, 0.45f, 0.45f, 0.75f, 180, 0.92f);
        r.Put("wastafel", 1.55f, 0, -3.6f, 0.6f, 0.85f, 0.52f, 0, 1.08f);
        r.Hang(() => r.Real("lemari_cermin", 1.55f, 1.22f, -3.81f));
        r.Real("lemari_kecil", -1.55f, 0, -3.69f); r.Small("cleaner_tin_01", -1.72f, 0.77f, -3.7f, 20); r.Small("jug_01", -1.42f, 0.77f, -3.7f, 200, 0.8f);
        r.Flat("Keset", -0.55f, 0, 0.6f, 1f, Floor7Art.Surface("KarpetAnak", "gingham_check", new Color(0.55f, 0.62f, 0.72f), 1.2f, true));
        float bangku = r.Real("painted_wooden_stool", 1.62f, 0, 0, 90, 1.1f); r.Real("medical_box", 1.66f, bangku, 0, 270, 0.85f); r.Small("bleach_bottle", 1.7f, 0, 0.42f, 280);
        r.Small("plunger", 1.15f, 0, 3.75f); r.Small("rubber_duck_toy", -1.5f, 0.18f, 0.4f, 60, 0.7f); r.Small("cleaner_tin_01", 1.1f, 0, -3.75f); r.Small("all_purpose_cleaner", -0.9f, 0, 0.62f, 200);
        r.Locker(-1.5f, 3.5f, 180);
        r.Coin(0.5f, 1.2f);
    }

    // 8 x 8 m
    static void Storage(RoomSketch r)
    {
        r.Put("steel_frame_shelves_01", 0, 0, 3.6f, 1.3f, 2.1f, 0.5f, 180);
        r.Put("steel_frame_shelves_01", 0, 0, -3.6f, 1.3f, 2.1f, 0.5f);
        r.Decor("cardboard_box_01", -0.25f, 1.1f, 3.6f, 0.4f, 0.32f, 0.36f, 90);
        r.Real("metal_toolbox", 1f, 0, -0.1f, 25, 1.25f);
        r.Decor("cardboard_box_01", -0.3f, 1.1f, -3.6f, 0.42f, 0.3f, 0.34f, 90);
        r.Real("kardus", -3.45f, 0, 3.5f, 172, 1.1f);
        r.Real("kardus", 3.45f, 0, -3.5f, -8, 1.15f);
        r.Put("wooden_ladder_02", -3.45f, 0, 0, 0.65f, 1.75f, 0.9f, 90);
        r.Put("wooden_crate_01", -0.2f, 0, 0, 1.3f, 0.6f, 0.75f);
        r.Real("Barrel_01", 1.55f, 0, -1.35f, 20); r.Real("barrel_03", 2.15f, 0, -1.05f, 80); r.Small("oil_tin", 1.75f, 0, -0.85f, 40, 1.2f);
        float kotak = r.Real("cardboard_box_01", -1.65f, 0, 1.6f, 10, 1.3f); r.Real("cardboard_box_01", -1.62f, kotak, 1.62f, 35, 1.1f); r.Real("cardboard_box_01", -1.15f, 0, 1.75f, 70, 1.05f);
        r.Shelf("worn_metal_rack", 3.55f, 0, 270, 1f, StorageGoods, 6); r.Small("metal_toolbox", -0.45f, 1.7f, 3.6f, 180, 0.8f); r.Small("can_rusted", 0.35f, 0.6f, 3.55f); r.Small("can_rusted", 0.5f, 0.6f, 3.6f, 70); r.Small("russian_food_cans_01", 0.1f, 1.1f, -3.6f, 0, 1.4f);
        r.Real("old_tyre", 0.55f, 0, 0.95f, Quaternion.Euler(90, 0, 0)); r.Papers(-0.9f, -1.1f, 5, 4); r.Lie("sledgehammer_01", 0.3f, 0, -0.75f, 60);
        r.Locker(3.5f, 3.5f, 180);
        r.Locker(-3.5f, -3.5f, 0);
        r.Coin(2, 1.5f); r.Coin(-2, -1.8f);
    }

    // 8 x 8 m
    static void Electrical(RoomSketch r)
    {
        foreach (var px in new[] { -0.52f, 0f, 0.52f })
            r.Put("utility_box_01", px, 0, 3.65f, 0.5f, 1.3f, 0.42f, 180);
        var panel = r.Extent();
        r.Add("Lampu Panel (gantung)", 0.52f, panel.max.y - 0.17f, panel.min.z + 0.02f, 0.05f, 0.05f, 0.05f, Mat("LampuPanel", 0xFF4020, 0, 0.3f, 3f));
        r.Put("portable_generator", 0, 0, -0.4f, 1.2f, 0.9f, 0.85f);
        r.Put("wooden_crate_02", -3.5f, 0, -3.5f, 0.75f, 0.42f, 0.5f);
        r.Put("metal_office_desk", 3.5f, 0, 0, 0.75f, 0.8f, 1.45f, 270);
        r.Shelf("worn_metal_rack", 0, -3.6f, 0, 1f, ToolGoods, 7); r.Real("metal_tool_chest", -3.65f, 0, 0, 90); r.Real("korean_fire_extinguisher_01", -3.6f, 0, 0.6f, 90); r.Lean("bolt_cutters_01", 0.85f, -3.7f, -12);
        r.Small("clipboard", 3.45f, 0.8f, -0.45f, 260); r.Real("metal_toolbox", 3.55f, 0.8f, 0.4f, 262, 1f); r.Real("metal_stool_02", 2.75f, 0, 0.1f, 0);
        r.Real("metal_jerrycan_green", 0.95f, 0, -0.25f, 60); r.Small("lubricant_spray", 0.85f, 0, 0.1f); r.Lie("pipe_wrench", -0.9f, 0, -0.7f, 40); r.Real("propane_tank", -3.5f, 0, 3.5f); r.Real("barrel_03", -3.0f, 0, 3.55f, 40);
        r.Add("Kabel A", -0.3f, 0.005f, 1.6f, 0.03f, 0.02f, 3.2f, Mat("Gelap", 0x0E0C0B)); r.Add("Kabel B", -0.22f, 0.005f, 1.6f, 0.03f, 0.02f, 3.2f, Mat("Gelap", 0x0E0C0B));
        r.Papers(1.6f, -1.4f, 8, 3);
        r.Glow(0.4f, 1.4f, 3.2f, 0xFF3018, 3f, 0.9f, 0.5f, 2f);
        r.Locker(3.5f, 3.5f, 180);
        r.Coin(-2, 1.5f); r.Coin(2, -2);
    }
}
