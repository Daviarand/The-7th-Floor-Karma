using System.Collections.Generic;
using System.Linq;
using Random = System.Random;

namespace SeventhFloor
{
    /// <summary>Tujuh catatan ibu, satu untuk tiap ruangan.</summary>
    public static class NoteLibrary
    {
        static readonly Dictionary<RoomType, string> Texts = new Dictionary<RoomType, string>
        {
            [RoomType.KamarAnak] = "Kamu gambar Ibu pakai sayap.\n\nKatamu, biar Ibu bisa jagain kamu dari atas.",
            [RoomType.Dapur] = "Nasinya di meja, habiskan ya.\n\nIbu sudah makan.",
            [RoomType.RuangKeluarga] = "Uang sekolahmu sudah Ibu bayar.\n\nGelang Ibu dijual saja, toh jarang dipakai.",
            [RoomType.Gudang] = "Sepatu pertamamu masih Ibu simpan.\n\nKecil sekali.",
            [RoomType.KamarOrangTua] = "Kata dokter Ibu harus istirahat.\n\nJangan bilang anakku, nanti dia kepikiran.",
            [RoomType.KamarMandi] = "Bengkaknya sudah kempis.\n\nKe tetangga, Ibu bilang Ibu jatuh.",
            [RoomType.RuangListrik] = "Lampu lorong mati lagi.\n\nIbu tunggu di depan lift saja, sampai kamu pulang.",
        };

        public static readonly RoomType[] Rooms = Texts.Keys.ToArray();

        public static int Count => Texts.Count;
        public static string TextFor(RoomType room) => Texts[room];

        /// <summary>Ruangan yang mendapat catatan pada percobaan ini; yang belum ditemukan didahulukan.</summary>
        public static List<RoomType> Pick(int count, ICollection<RoomType> found, Random rng)
        {
            var rooms = Rooms.ToList();
            FloorLayoutGenerator.Shuffle(rooms, rng);
            return rooms.OrderBy(r => found.Contains(r) ? 1 : 0).Take(count).ToList();
        }
    }
}
