using System.Collections.Generic;
using System.Linq;
using Random = System.Random;

namespace SeventhFloor
{
    public enum Loot { Key, Note, Battery, Coin }

    /// <summary>
    /// Membagi kunci, catatan, baterai, dan koin ke perabot. Satu perabot satu benda selama tempatnya cukup,
    /// jadi sebagian memang kosong.
    /// </summary>
    public static class LootPlanner
    {
        /// <param name="where">Ruangan tiap perabot; null berarti lorong.</param>
        /// <param name="avoid">Perabot yang berisi kunci pada percobaan sebelumnya.</param>
        public static List<Loot>[] Plan(IReadOnlyList<RoomType?> where, IReadOnlyList<RoomType> keyRooms, IReadOnlyList<RoomType> noteRooms,
            int batteries, int coins, ISet<int> avoid, Random rng)
        {
            var result = where.Select(_ => new List<Loot>()).ToArray();
            var all = Enumerable.Range(0, where.Count).ToList();
            FloorLayoutGenerator.Shuffle(all, rng);

            foreach (var room in keyRooms)
            {
                var spots = all.Where(i => where[i] == room && result[i].Count == 0).ToList();
                if (spots.Count == 0) throw new System.InvalidOperationException($"Tidak ada perabot yang bisa dibuka di {room}");
                result[spots.OrderBy(i => avoid != null && avoid.Contains(i) ? 1 : 0).First()].Add(Loot.Key);
            }
            foreach (var room in noteRooms)
            {
                var spots = all.Where(i => where[i] == room).ToList();
                if (spots.Count > 0) result[Emptiest(spots, result)].Add(Loot.Note);
            }

            // Baterai tersebar: satu untuk tiap ruangan dulu, baru sisanya.
            var rooms = all.Select(i => where[i]).Where(r => r != null && r != RoomType.Lobi).Distinct().ToList();
            for (int n = 0; n < batteries && rooms.Count > 0; n++)
            {
                var room = rooms[n % rooms.Count];
                result[Emptiest(all.Where(i => where[i] == room).ToList(), result)].Add(Loot.Battery);
            }
            for (int n = 0; n < coins && all.Count > 0; n++) result[Emptiest(all, result)].Add(Loot.Coin);
            return result;
        }

        static int Emptiest(List<int> spots, List<Loot>[] result) => spots.OrderBy(i => result[i].Count).First();
    }
}
