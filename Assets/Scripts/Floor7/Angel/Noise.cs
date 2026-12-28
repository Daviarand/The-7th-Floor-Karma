using System;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Suara yang bisa didengar Angel. Pembuat suara tidak perlu mengenal Angel.</summary>
    public static class Noise
    {
        public const float Run = 10f, Door = 7f, Search = 5f, Drawer = 4f, Walk = 3f, Sneak = 1.2f;

        public static event Action<Vector3, float> Emitted;

        public static void Emit(Vector3 position, float radius) => Emitted?.Invoke(position, radius);
    }
}
