using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Yang berubah pada tiap putaran cerita, di luar tingkat kesulitan.</summary>
    public class LoopRules
    {
        /// <summary>Setelah putaran sebanyak ini, ceritanya berakhir.</summary>
        public const int Count = 3;

        /// <summary>Pengali kecepatan mengejar Angel.</summary>
        public float AngelSpeed { get; private set; } = 1f;
        public int Batteries { get; private set; } = 5;
        /// <summary>Bagian lampu yang sudah mati sejak awal.</summary>
        public float DeadLamps { get; private set; }
        /// <summary>Retakan yang tersisa dari putaran sebelumnya.</summary>
        public float Residue { get; private set; }
        /// <summary>Kalimat yang memberi tahu pemain apa yang berbeda.</summary>
        public string Notice { get; private set; } = "";

        static readonly LoopRules[] All =
        {
            new LoopRules(),
            new LoopRules { AngelSpeed = 1.1f, Batteries = 4, Residue = 0.14f, Notice = "Ia lebih cepat dari sebelumnya, dan baterainya berkurang" },
            new LoopRules { AngelSpeed = 1.2f, Batteries = 3, DeadLamps = 0.25f, Residue = 0.28f, Notice = "Sebagian lampu sudah mati, dan ia semakin cepat" },
        };

        public static LoopRules For(int loop) => All[Mathf.Clamp(loop, 0, All.Length - 1)];
    }
}
