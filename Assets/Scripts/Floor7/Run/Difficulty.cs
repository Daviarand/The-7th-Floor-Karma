using UnityEngine;

namespace SeventhFloor
{
    public enum Difficulty { Easy, Medium, Hard }

    /// <summary>Semua yang berubah menurut tingkat kesulitan. Sedang adalah patokannya.</summary>
    public class DifficultyRules
    {
        public string Name { get; private set; }
        public string Blurb { get; private set; }
        public int Lives { get; private set; } = 3;
        /// <summary>Kecepatan mengejar untuk 0, 1, dan 2 kunci (m/detik).</summary>
        public float[] Chase { get; private set; }
        public float Rage { get; private set; }
        public float Sight { get; private set; }
        /// <summary>Lama Angel mencari setelah kehilangan pemain (detik).</summary>
        public Vector2 Search { get; private set; }
        /// <summary>Lama ia bisa ditatap sebelum lampu padam (detik).</summary>
        public Vector2 Stare { get; private set; }
        /// <summary>Pemain diberi tahu ada tidaknya kunci begitu masuk ruangan.</summary>
        public bool KeyHint { get; private set; }
        /// <summary>Bagian peta yang pernah dilewati tetap terlihat samar.</summary>
        public bool RemembersMap { get; private set; } = true;

        static readonly DifficultyRules[] All =
        {
            new DifficultyRules
            {
                Name = "MUDAH", Blurb = "Angel lebih lambat. Kamu diberi tahu jika ada kunci di ruangan.",
                Chase = new[] { 3.3f, 3.6f, 4f }, Rage = 4.6f, Sight = 10f,
                Search = new Vector2(4, 7), Stare = new Vector2(8, 11), KeyHint = true
            },
            new DifficultyRules
            {
                Name = "SEDANG", Blurb = "Tanpa petunjuk letak kunci. Peta mengingat jalan yang sudah dilewati.",
                Chase = new[] { 3.8f, 4.2f, 4.6f }, Rage = 5.2f, Sight = 12f,
                Search = new Vector2(6, 10), Stare = new Vector2(6, 9)
            },
            new DifficultyRules
            {
                Name = "SULIT", Blurb = "Dua nyawa. Angel lebih cepat, dan peta melupakan jalan di belakangmu.",
                Lives = 2, Chase = new[] { 4.3f, 4.7f, 5.1f }, Rage = 5.6f, Sight = 14f,
                Search = new Vector2(9, 14), Stare = new Vector2(4, 6), RemembersMap = false
            },
        };

        public static DifficultyRules For(Difficulty d) => All[(int)d];
    }
}
