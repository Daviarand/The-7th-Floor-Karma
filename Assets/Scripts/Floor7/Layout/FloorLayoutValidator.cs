using System;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Memastikan denah adil: semua tempat bisa dicapai dan tidak ada lorong buntu.</summary>
    public static class FloorLayoutValidator
    {
        public static bool IsValid(FloorLayout layout, out string reason)
        {
            reason = Check(layout);
            return reason == null;
        }

        static string Check(FloorLayout layout)
        {
            var types = (RoomType[])Enum.GetValues(typeof(RoomType));
            if (layout.Rooms.Count != types.Length) return $"jumlah ruangan {layout.Rooms.Count}";

            var bounds = new RectInt(0, 0, FloorLayout.Size, FloorLayout.Size);
            for (int i = 0; i < layout.Rooms.Count; i++)
            {
                var a = layout.Rooms[i];
                if (a.Area.xMin < 0 || a.Area.yMin < 0 || a.Area.xMax > bounds.xMax || a.Area.yMax > bounds.yMax)
                    return $"{a.Type} keluar peta";
                var padded = new RectInt(a.Area.x - 1, a.Area.y - 1, a.Area.width + 2, a.Area.height + 2);
                for (int j = i + 1; j < layout.Rooms.Count; j++)
                {
                    if (layout.Rooms[j].Type == a.Type) return $"{a.Type} ganda";
                    if (padded.Overlaps(layout.Rooms[j].Area)) return $"{a.Type} terlalu dekat {layout.Rooms[j].Type}";
                }
            }

            var lobby = layout.Room(RoomType.Lobi).Area;
            if (!TouchesEdge(lobby)) return "lobi tidak di tepi";

            foreach (var type in types)
            {
                int min = type == RoomType.KamarMandi || type == RoomType.Gudang ? 1 : 2;
                if (layout.DoorCount(type) < min) return $"{type} kurang pintu";
            }

            var dist = layout.DistancesFrom(lobby.min);
            foreach (var cell in bounds.allPositionsWithin)
            {
                if (dist[cell.x, cell.y] < 0) return $"sel {cell} terputus";
                if (layout.RoomAt(cell) == null && ExitCount(layout, cell) < 2) return $"lorong {cell} buntu";
            }
            return null;
        }

        public static bool TouchesEdge(RectInt a) =>
            a.xMin == 0 || a.yMin == 0 || a.xMax == FloorLayout.Size || a.yMax == FloorLayout.Size;

        public static int ExitCount(FloorLayout layout, Vector2Int cell)
        {
            int n = 0;
            foreach (var dir in FloorLayout.Directions)
                if (layout.GetEdge(cell, dir) != EdgeType.Wall) n++;
            return n;
        }
    }
}
