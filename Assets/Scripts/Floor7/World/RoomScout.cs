using System;
using System.Collections.Generic;
using UnityEngine;

namespace SeventhFloor
{
    public enum RoomStatus { Unseen, Empty, HasKey, KeyTaken }

    /// <summary>
    /// Mencatat ruangan yang sudah dimasuki pemain dan apa hasilnya, supaya ia tidak
    /// perlu menebak apakah sebuah ruangan memang kosong atau kuncinya terlewat.
    /// </summary>
    [RequireComponent(typeof(FloorBuilder))]
    public class RoomScout : MonoBehaviour
    {
        public static RoomScout Instance { get; private set; }

        [Tooltip("Pemain harus sejauh ini melewati ambang pintu (m)")] public float inset = 0.4f;

        readonly HashSet<RoomType> visited = new HashSet<RoomType>();
        FloorBuilder floor;
        FloorLayout known;
        Transform player;

        /// <summary>Ruangan tempat pemain berada; null berarti lorong.</summary>
        public RoomType? Current { get; private set; }
        /// <summary>Banyaknya ruangan yang sudah diperiksa, tanpa lobi.</summary>
        public int Checked => visited.Count - (visited.Contains(RoomType.Lobi) ? 1 : 0);
        public int Total => floor.Layout.Rooms.Count - 1;

        public event Action<RoomType> Entered;

        void Awake()
        {
            Instance = this;
            floor = GetComponent<FloorBuilder>();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (!floor.IsReady) return;
            if (known != floor.Layout)
            {
                known = floor.Layout;
                visited.Clear();
                Current = null;
            }
            if (player == null)
            {
                var body = GameObject.FindGameObjectWithTag("Player");
                if (body == null) return;
                player = body.transform;
            }
            var room = RoomAround(transform.InverseTransformPoint(player.position));
            if (room == Current) return;
            Current = room;
            if (room == null) return;
            visited.Add(room.Value);
            Entered?.Invoke(room.Value);
        }

        RoomType? RoomAround(Vector3 local)
        {
            var room = known.RoomAt(FloorLayout.CellAt(local));
            if (room == null) return null;
            // Di ambang pintu, jawaban lama dipertahankan supaya tidak berkedip.
            if (room.Value.Type == Current) return Current;
            var area = room.Value.Area;
            var d = local - known.AreaCenter(area);
            bool inside = Mathf.Abs(d.x) <= area.width * FloorLayout.CellSize * 0.5f - inset
                && Mathf.Abs(d.z) <= area.height * FloorLayout.CellSize * 0.5f - inset;
            return inside ? room.Value.Type : (RoomType?)null;
        }

        public RoomStatus Status(RoomType type)
        {
            if (!visited.Contains(type)) return RoomStatus.Unseen;
            foreach (var key in floor.KeysLeft) if (key.Room == type) return RoomStatus.HasKey;
            foreach (var t in floor.KeyRooms) if (t == type) return RoomStatus.KeyTaken;
            return RoomStatus.Empty;
        }

        public static string NameOf(RoomType type)
        {
            switch (type)
            {
                case RoomType.Lobi: return "Lobi Lift";
                case RoomType.KamarAnak: return "Kamar Anak";
                case RoomType.KamarOrangTua: return "Kamar Orang Tua";
                case RoomType.RuangKeluarga: return "Ruang Keluarga";
                case RoomType.KamarMandi: return "Kamar Mandi";
                case RoomType.RuangListrik: return "Ruang Listrik";
                default: return type.ToString();
            }
        }

        /// <summary>Kalimat singkat tentang isi ruangan yang sedang dimasuki.</summary>
        public static string Describe(RoomType type, RoomStatus status)
        {
            if (type == RoomType.Lobi) return "Tempat liftnya berhenti";
            switch (status)
            {
                case RoomStatus.HasKey: return "Ada kunci di ruangan ini";
                case RoomStatus.KeyTaken: return "Kuncinya sudah kau ambil";
                case RoomStatus.Empty: return "Tidak ada kunci di sini";
                default: return "";
            }
        }
    }
}
