using UnityEngine;

namespace SeventhFloor
{
    /// <summary>
    /// Kelompok perabot yang menempel di satu dinding utuh. Titik asalnya di kaki dinding,
    /// sumbu Z ke arah ruangan. Dipasang FloorBuilder setelah letak pintu diketahui.
    /// </summary>
    public class WallSet : MonoBehaviour
    {
        public float width = 1.9f;
        public float depth = 0.6f;
        public float height = 1f;

        /// <summary>Terlalu tinggi untuk digantungi hiasan dinding di atasnya.</summary>
        public bool Tall => height > 1.1f;
    }
}
