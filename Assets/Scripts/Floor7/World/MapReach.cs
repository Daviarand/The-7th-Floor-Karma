using System;
using System.Collections.Generic;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Sel yang terlihat dari tempat pemain berdiri. Dinding dan pintu tertutup menghalangi.</summary>
    public static class MapReach
    {
        /// <returns>Sel yang terjangkau beserta jaraknya dalam langkah.</returns>
        public static Dictionary<Vector2Int, int> From(FloorLayout layout, Vector2Int cell, int steps, Func<Vector2Int, Vector2Int, bool> doorOpen)
        {
            var found = new Dictionary<Vector2Int, int>();
            if (!FloorLayout.InBounds(cell)) return found;
            found[cell] = 0;
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(cell);
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                if (found[c] == steps) continue;
                foreach (var dir in FloorLayout.Directions)
                {
                    var n = c + dir;
                    if (!FloorLayout.InBounds(n) || found.ContainsKey(n)) continue;
                    var edge = layout.GetEdge(c, dir);
                    if (edge == EdgeType.Wall || edge == EdgeType.Door && !doorOpen(c, dir)) continue;
                    found[n] = found[c] + 1;
                    queue.Enqueue(n);
                }
            }
            return found;
        }
    }
}
