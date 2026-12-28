namespace SeventhFloor
{
    /// <summary>
    /// Mode untuk menguji game, dimulai dari tombol DEVELOPER di menu utama.
    /// Build expo memakai FLOOR7_EXPO, jadi tombolnya tidak ada sama sekali.
    /// </summary>
    public static class DevMode
    {
#if FLOOR7_EXPO
        public const bool Available = false;
#else
        public const bool Available = true;
#endif
        public static bool Active { get; private set; }

        // Bertahan saat scene dimuat ulang.
        public static bool Invincible, Endless, Fast, AngelStopped;

        public static void Begin() => Active = Available;

        /// <summary>Permainan biasa selalu dimulai tanpa bantuan apa pun.</summary>
        public static void End() => Active = Invincible = Endless = Fast = AngelStopped = MapFog.RevealAll = false;
    }
}
