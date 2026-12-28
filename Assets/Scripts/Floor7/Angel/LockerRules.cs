namespace SeventhFloor
{
    public static class LockerRules
    {
        public const int SafeUses = 2;
        public const float SeenWindow = 2f;

        /// <param name="uses">Berapa kali loker ini dipakai, termasuk yang sekarang.</param>
        /// <param name="hunting">Angel sedang mengejar, menyelidiki, atau mencari.</param>
        public static bool Finds(bool rage, float secondsSinceSeen, int uses, bool hunting) =>
            rage || secondsSinceSeen <= SeenWindow || (hunting && uses > SafeUses);
    }
}
