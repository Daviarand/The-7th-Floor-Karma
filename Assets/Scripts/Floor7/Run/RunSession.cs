using System.Collections.Generic;

namespace SeventhFloor
{
    /// <summary>Data yang bertahan saat scene dimuat ulang: denah dan nomor percobaan.</summary>
    public static class RunSession
    {
        /// <summary>false sampai ada permainan yang dimulai dari menu atau editor.</summary>
        public static bool Started { get; private set; }
        public static int Seed { get; private set; }
        public static int Attempt { get; private set; }
        /// <summary>true jika percobaan ini mengulang putaran yang gagal, bukan putaran baru.</summary>
        public static bool RepeatingLoop { get; private set; }
        /// <summary>Titik kunci percobaan sebelumnya, supaya tidak dipakai dua kali berturut-turut.</summary>
        public static HashSet<string> LastKeySpots { get; private set; } = new HashSet<string>();
        public static RunState Current { get; private set; } = new RunState();

        /// <summary>Berubah tiap percobaan, jadi letak kunci diacak ulang pada denah yang sama.</summary>
        public static int KeySeed => unchecked(Seed * 31 + Attempt * 7919);

        public static void NewGame(int seed)
        {
            Started = true;
            Seed = seed;
            Attempt = 0;
            RepeatingLoop = false;
            LastKeySpots.Clear();
        }

        public static void Retry(bool escaped = false)
        {
            Attempt++;
            RepeatingLoop = !escaped;
        }

        public static void BeginRun() => Current = new RunState();
    }
}
