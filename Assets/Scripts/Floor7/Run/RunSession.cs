namespace SeventhFloor
{
    /// <summary>Data yang bertahan saat scene dimuat ulang: denah dan nomor percobaan.</summary>
    public static class RunSession
    {
        /// <summary>false sampai ada permainan yang dimulai dari menu atau editor.</summary>
        public static bool Started { get; private set; }
        public static int Seed { get; private set; }
        public static int Attempt { get; private set; }
        public static RunState Current { get; private set; } = new RunState();

        /// <summary>Berubah tiap percobaan, jadi letak kunci diacak ulang pada denah yang sama.</summary>
        public static int KeySeed => unchecked(Seed * 31 + Attempt * 7919);

        public static void NewGame(int seed)
        {
            Started = true;
            Seed = seed;
            Attempt = 0;
        }

        public static void Retry() => Attempt++;

        public static void BeginRun() => Current = new RunState();
    }
}
