using System.Collections.Generic;
using System.Linq;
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
        /// <summary>Putaran cerita: 0, 1, 2. Sama dengan LoopRules.Count jika pemain sudah lolos dari putaran terakhir.</summary>
        public static int Loop { get; private set; }
        public static LoopRules LoopRules => LoopRules.For(Loop);
        public static bool StoryDone => Loop >= LoopRules.Count;
        /// <summary>Waktu bermain dalam detik, tanpa jeda, cutscene, dan membaca catatan.</summary>
        public static float Elapsed { get; set; }
        /// <summary>Berapa kali kehabisan nyawa.</summary>
        public static int Deaths { get; private set; }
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
            Attempt = Loop = Deaths = 0;
            Elapsed = 0f;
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
            if (!escaped) return;
            Loop++;
            ForgetMap();
        }

        public static void CountDeath() => Deaths++;

        /// <summary>Melompat ke putaran lain; hanya untuk mode developer.</summary>
        public static void JumpTo(int loop)
        {
            Loop = Mathf.Clamp(loop, 0, LoopRules.Count);
            Attempt++;
            RepeatingLoop = false;
            ForgetMap();
        }

        public static SaveGame.Data Export() => new SaveGame.Data
        {
            seed = Seed, loop = Loop, attempt = Attempt, difficulty = (int)Difficulty, deaths = Deaths, repeating = RepeatingLoop, elapsed = Elapsed,
            notes = NotesFound.Select(n => (int)n).ToArray(), rooms = KnownRooms.Select(r => (int)r).ToArray(),
            explored = Explored.Select(c => c.x + c.y * FloorLayout.Size).ToArray()
        };

        public static void Import(SaveGame.Data data)
        {
            NewGame(data.seed, (Difficulty)data.difficulty);
            Loop = Mathf.Clamp(data.loop, 0, LoopRules.Count);
            Attempt = data.attempt;
            Deaths = data.deaths;
            RepeatingLoop = data.repeating;
            Elapsed = data.elapsed;
            foreach (int n in data.notes ?? new int[0]) NotesFound.Add((RoomType)n);
            foreach (int r in data.rooms ?? new int[0]) KnownRooms.Add((RoomType)r);
            foreach (int c in data.explored ?? new int[0]) Explored.Add(new Vector2Int(c % FloorLayout.Size, c / FloorLayout.Size));
        }

        public static void BeginRun() => Current = new RunState(Rules.Lives);
    }
}
