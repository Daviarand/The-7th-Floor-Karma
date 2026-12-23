using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Isi satu ruangan rancangan manual. Titik asal prefab adalah tengah ruangan.</summary>
    public class RoomContent : MonoBehaviour
    {
        public RoomType type;
        public Material floorMaterial;
        [Tooltip("Tempat kunci bisa muncul")] public Transform[] keySpots;
        [Tooltip("Tempat loker, dengan sumbu Z ke arah depan pintunya")] public Transform[] lockerSpots;
        public GameObject lockerPrefab;
        [Tooltip("Tempat koin bisa muncul")] public Transform[] coinSpots;
        [Tooltip("Perabot untuk dinding yang tidak berpintu")] public WallSet[] wallSets;
    }
}
