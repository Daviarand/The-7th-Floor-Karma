using System.Collections.Generic;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Data yang bertahan saat scene dimuat ulang: denah dan nomor percobaan.</summary>
    public static class RunSession
    {
        /// <summary>false sampai ada permainan yang dimulai dari menu atau editor.</summary>
        public static bool Started { get; private set; }
        public static int Seed { get; private set; }
        public static int Attempt { get; private set; }
        public static Difficulty Difficulty { get; private set; } = Difficulty.Medium;
        public static DifficultyRules Rules => DifficultyRules.For(Difficulty);
        /// <summary>true jika percobaan ini mengulang putaran yang gagal, bukan putaran baru.</summary>
        public static bool RepeatingLoop { get; private set; }
        /// <summary>Titik kunci percobaan sebelumnya, supaya tidak dipakai dua kali berturut-turut.</summary>
        public static HashSet<string> LastKeySpots { get; private set; } = new HashSet<string>();
        /// <summary>Sel yang pernah terlihat di peta HP. Tetap diingat setelah mati, karena denahnya sama.</summary>
        public static HashSet<Vector2Int> Explored { get; private set; } = new HashSet<Vector2Int>();
        /// <summary>Ruangan yang pernah dimasuki, jadi namanya tampil di peta.</summary>
        public static HashSet<RoomType> KnownRooms { get; private set; } = new HashSet<RoomType>();
        /// <summary>Catatan ibu yang sudah dibaca sejak permainan baru.</summary>
        public static HashSet<RoomType> NotesFound { get; private set; } = new HashSet<RoomType>();
        public static RunState Current { get; private set; } = new RunState();

        /// <summary>Berubah tiap percobaan, jadi letak kunci diacak ulang pada denah yang sama.</summary>
        public static int KeySeed => unchecked(Seed * 31 + Attempt * 7919);

        public static void NewGame(int seed, Difficulty difficulty = Difficulty.Medium)
        {
            Started = true;
            Seed = seed;
            Difficulty = difficulty;
            Attempt = 0;
            RepeatingLoop = false;
            LastKeySpots.Clear();
            NotesFound.Clear();
            ForgetMap();
        }

        static void ForgetMap()
        {
            Explored.Clear();
            KnownRooms.Clear();
        }

        public static void Retry(bool escaped = false)
        {
            Attempt++;
            RepeatingLoop = !escaped;
            // Putaran cerita berikutnya dimulai dengan peta gelap lagi.
            if (escaped) ForgetMap();
        }

        public static void BeginRun() => Current = new RunState(Rules.Lives);
    }
}
