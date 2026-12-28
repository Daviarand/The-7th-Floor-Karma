using System.Linq;
using Random = System.Random;

namespace SeventhFloor
{
    /// <summary>Memilih tiga ruangan kunci. Satu di antaranya selalu jauh dari lobi.</summary>
    public static class KeyPlanner
    {
        public static RoomType[] Pick(FloorLayout layout, int seed)
        {
            var rng = new Random(seed);
            var byDistance = layout.Rooms.Select(r => r.Type).Where(t => t != RoomType.Lobi)
                .OrderByDescending(layout.DistanceFromLobby).ThenBy(t => t).ToList();
            var far = byDistance[rng.Next(3)];
            byDistance.Remove(far);
            FloorLayoutGenerator.Shuffle(byDistance, rng);
            var result = new[] { far, byDistance[0], byDistance[1] };
            FloorLayoutGenerator.Shuffle(result, rng);
            return result;
        }
    }
}
