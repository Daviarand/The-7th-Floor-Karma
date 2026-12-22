using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;

namespace SeventhFloor
{
    /// <summary>Menyusun denah dari seed. Seed yang sama selalu memberi denah yang sama.</summary>
    public static class FloorLayoutGenerator
    {
        public const int MaxAttempts = 20;
        public const int FallbackSeed = 42;
        const int PlacementTries = 200;

        // Yang besar ditempatkan dulu karena paling sulit mendapat tempat.
        static readonly (RoomType type, Vector2Int size)[] RoomSizes =
        {
            (RoomType.RuangKeluarga, new Vector2Int(3, 3)),
            (RoomType.KamarOrangTua, new Vector2Int(3, 2)),
            (RoomType.Lobi, new Vector2Int(2, 2)),
            (RoomType.KamarAnak, new Vector2Int(2, 2)),
            (RoomType.Dapur, new Vector2Int(2, 2)),
            (RoomType.Gudang, new Vector2Int(2, 2)),
            (RoomType.RuangListrik, new Vector2Int(2, 2)),
            (RoomType.KamarMandi, new Vector2Int(1, 2)),
        };

        public static FloorLayout Generate(int seed)
        {
            for (int i = 0; i < MaxAttempts; i++)
                if (TryGenerate(unchecked(seed + i * 7919), out var layout)) return layout;
            Debug.LogWarning($"Denah seed {seed} gagal {MaxAttempts} kali, memakai denah cadangan.");
            TryGenerate(FallbackSeed, out var fallback);
            return fallback;
        }

        public static bool TryGenerate(int seed, out FloorLayout layout)
        {
            var rng = new Random(seed);
            layout = null;
            var rooms = PlaceRooms(rng);
            if (rooms == null) return false;
            layout = new FloorLayout(seed, rooms);
            OpenRoomInteriors(layout);
            CarveCorridors(layout, rng);
            AddDoors(layout, rng);
            OpenDeadEnds(layout, rng);
            return FloorLayoutValidator.IsValid(layout, out _);
        }

        static List<RoomPlacement> PlaceRooms(Random rng)
        {
            var placed = new List<RoomPlacement>();
            foreach (var (type, size) in RoomSizes)
            {
                bool ok = false;
                for (int t = 0; t < PlacementTries && !ok; t++)
                {
                    var area = new RectInt(rng.Next(FloorLayout.Size - size.x + 1), rng.Next(FloorLayout.Size - size.y + 1), size.x, size.y);
                    if (type == RoomType.Lobi && !FloorLayoutValidator.TouchesEdge(area)) continue;
                    var padded = new RectInt(area.x - 1, area.y - 1, area.width + 2, area.height + 2);
                    if (placed.Any(p => padded.Overlaps(p.Area))) continue;
                    placed.Add(new RoomPlacement(type, area));
                    ok = true;
                }
                if (!ok) return null;
            }
            return placed;
        }

        static void OpenRoomInteriors(FloorLayout layout)
        {
            foreach (var room in layout.Rooms)
                foreach (var cell in room.Area.allPositionsWithin)
                    foreach (var dir in FloorLayout.Directions)
                        if (room.Area.Contains(cell + dir)) layout.SetEdge(cell, dir, EdgeType.Open);
        }

        static bool IsCorridor(FloorLayout layout, Vector2Int cell) =>
            FloorLayout.InBounds(cell) && layout.RoomAt(cell) == null;

        static void CarveCorridors(FloorLayout layout, Random rng)
        {
            var start = new RectInt(0, 0, FloorLayout.Size, FloorLayout.Size).AllCells().First(c => IsCorridor(layout, c));
            var visited = new HashSet<Vector2Int> { start };
            var stack = new Stack<Vector2Int>();
            stack.Push(start);
            while (stack.Count > 0)
            {
                var cell = stack.Peek();
                var options = FloorLayout.Directions
                    .Where(d => IsCorridor(layout, cell + d) && !visited.Contains(cell + d)).ToList();
                if (options.Count == 0) { stack.Pop(); continue; }
                var dir = options[rng.Next(options.Count)];
                layout.SetEdge(cell, dir, EdgeType.Open);
                visited.Add(cell + dir);
                stack.Push(cell + dir);
            }
        }

        static void AddDoors(FloorLayout layout, Random rng)
        {
            foreach (var room in layout.Rooms)
            {
                var spots = new List<(Vector2Int cell, Vector2Int dir)>();
                foreach (var cell in room.Area.allPositionsWithin)
                    foreach (var dir in FloorLayout.Directions)
                        if (IsCorridor(layout, cell + dir)) spots.Add((cell, dir));
                Shuffle(spots, rng);

                int count = room.Type == RoomType.KamarMandi || room.Type == RoomType.Gudang ? 1 : 2;
                var usedSides = new HashSet<Vector2Int>();
                // Pintu diutamakan di sisi berbeda supaya ruangan punya jalan memutar.
                foreach (var (cell, dir) in spots)
                {
                    if (usedSides.Count == count) break;
                    if (usedSides.Add(dir)) layout.SetEdge(cell, dir, EdgeType.Door);
                }
            }
        }

        static void OpenDeadEnds(FloorLayout layout, Random rng)
        {
            foreach (var cell in new RectInt(0, 0, FloorLayout.Size, FloorLayout.Size).AllCells())
            {
                if (!IsCorridor(layout, cell)) continue;
                while (FloorLayoutValidator.ExitCount(layout, cell) < 2)
                {
                    var walls = FloorLayout.Directions
                        .Where(d => FloorLayout.InBounds(cell + d) && layout.GetEdge(cell, d) == EdgeType.Wall).ToList();
                    if (walls.Count == 0) break;
                    var toCorridor = walls.Where(d => IsCorridor(layout, cell + d)).ToList();
                    if (toCorridor.Count > 0) layout.SetEdge(cell, toCorridor[rng.Next(toCorridor.Count)], EdgeType.Open);
                    else layout.SetEdge(cell, walls[rng.Next(walls.Count)], EdgeType.Door);
                }
            }
        }

        internal static void Shuffle<T>(IList<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        static IEnumerable<Vector2Int> AllCells(this RectInt area)
        {
            foreach (var c in area.allPositionsWithin) yield return c;
        }
    }
}
