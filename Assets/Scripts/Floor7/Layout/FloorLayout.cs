using System.Collections.Generic;
using UnityEngine;

namespace SeventhFloor
{
    public enum RoomType { Lobi, KamarAnak, KamarOrangTua, Dapur, RuangKeluarga, KamarMandi, Gudang, RuangListrik }

    public enum EdgeType { Wall, Open, Door }

    public readonly struct RoomPlacement
    {
        public readonly RoomType Type;
        public readonly RectInt Area;
        public RoomPlacement(RoomType type, RectInt area) { Type = type; Area = area; }
    }

    /// <summary>Data denah satu lantai: letak ruangan serta dinding dan pintu di antara sel.</summary>
    public class FloorLayout
    {
        public const int Size = 12;
        public const float CellSize = 4f;
        public static readonly Vector2Int[] Directions = { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };

        readonly List<RoomPlacement> rooms;
        // Tiap sel hanya menyimpan sisi kanan dan atasnya; sisi lain milik tetangganya.
        readonly EdgeType[,] right = new EdgeType[Size, Size];
        readonly EdgeType[,] up = new EdgeType[Size, Size];

        public int Seed { get; }
        public IReadOnlyList<RoomPlacement> Rooms => rooms;

        public FloorLayout(int seed, List<RoomPlacement> rooms)
        {
            Seed = seed;
            this.rooms = rooms;
        }

        public static bool InBounds(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < Size && c.y < Size;

        public EdgeType GetEdge(Vector2Int cell, Vector2Int dir)
        {
            if (!InBounds(cell) || !InBounds(cell + dir)) return EdgeType.Wall;
            if (dir == Vector2Int.right) return right[cell.x, cell.y];
            if (dir == Vector2Int.up) return up[cell.x, cell.y];
            return GetEdge(cell + dir, -dir);
        }

        public void SetEdge(Vector2Int cell, Vector2Int dir, EdgeType type)
        {
            if (!InBounds(cell) || !InBounds(cell + dir)) return;
            if (dir == Vector2Int.right) right[cell.x, cell.y] = type;
            else if (dir == Vector2Int.up) up[cell.x, cell.y] = type;
            else SetEdge(cell + dir, -dir, type);
        }

        public RoomPlacement? RoomAt(Vector2Int cell)
        {
            foreach (var r in rooms) if (r.Area.Contains(cell)) return r;
            return null;
        }

        public RoomPlacement Room(RoomType type)
        {
            foreach (var r in rooms) if (r.Type == type) return r;
            throw new KeyNotFoundException($"Ruangan {type} tidak ada di denah");
        }

        public int DoorCount(RoomType type)
        {
            int n = 0;
            foreach (var cell in Room(type).Area.allPositionsWithin)
                foreach (var dir in Directions)
                    if (GetEdge(cell, dir) == EdgeType.Door) n++;
            return n;
        }

        /// <summary>Jarak langkah dari satu sel ke semua sel; -1 berarti tidak terhubung.</summary>
        public int[,] DistancesFrom(Vector2Int from)
        {
            var dist = new int[Size, Size];
            for (int x = 0; x < Size; x++) for (int y = 0; y < Size; y++) dist[x, y] = -1;
            var queue = new Queue<Vector2Int>();
            dist[from.x, from.y] = 0;
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                foreach (var dir in Directions)
                {
                    var n = c + dir;
                    if (GetEdge(c, dir) == EdgeType.Wall || dist[n.x, n.y] >= 0) continue;
                    dist[n.x, n.y] = dist[c.x, c.y] + 1;
                    queue.Enqueue(n);
                }
            }
            return dist;
        }

        public int PathDistance(Vector2Int from, Vector2Int to) => DistancesFrom(from)[to.x, to.y];

        public int DistanceFromLobby(RoomType type) =>
            PathDistance(Room(RoomType.Lobi).Area.min, Room(type).Area.min);

        public Vector3 CellCenter(Vector2Int cell)
        {
            float offset = (Size - 1) * 0.5f;
            return new Vector3((cell.x - offset) * CellSize, 0f, (cell.y - offset) * CellSize);
        }

        /// <summary>Kebalikan CellCenter: sel di titik lokal ini, bisa saja di luar peta.</summary>
        public static Vector2Int CellAt(Vector3 local)
        {
            const float offset = Size * 0.5f;
            return new Vector2Int(Mathf.FloorToInt(local.x / CellSize + offset), Mathf.FloorToInt(local.z / CellSize + offset));
        }

        public Vector3 AreaCenter(RectInt area) =>
            (CellCenter(area.min) + CellCenter(area.max - Vector2Int.one)) * 0.5f;
    }
}
