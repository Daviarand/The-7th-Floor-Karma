using System;
using System.Collections.Generic;
using SeventhFloor;
using Unity.AI.Navigation;
using UnityEngine;

// Aturan perabot: minimal 1,2 m dari tengah sisi tiap sel tepi, karena pintu bisa muncul di sana.
// Di sepanjang dinding berarti hanya sudut (0,8 m) dan sambungan antar sel (+-0,8 m) yang boleh dipakai.
public static partial class Floor7Setup
{
    class RoomSketch
    {
        public readonly List<Transform> Keys = new List<Transform>();
        public readonly List<Transform> Coins = new List<Transform>();
        public readonly List<Transform> Lockers = new List<Transform>();
        readonly Transform root, furniture;

        public RoomSketch(Transform root)
        {
            this.root = root;
            furniture = Group(root, "Perabot");
            // Bagian atas perabot tidak boleh menjadi jalur Angel.
            var mod = furniture.gameObject.AddComponent<NavMeshModifier>();
            mod.overrideArea = true;
            mod.area = 1;
        }

        /// <summary>y adalah tinggi alas benda, bukan tengahnya.</summary>
        public void Add(string name, float x, float y, float z, float w, float h, float d, Material m) =>
            Box(furniture, name, new Vector3(x, y + h / 2, z), new Vector3(w, h, d), m);

        /// <summary>Karpet dan sejenisnya: terlihat, tapi tidak menghalangi jalan.</summary>
        public void Flat(string name, float x, float z, float w, float d, Material m)
        {
            var go = Box(root, name, new Vector3(x, 0.01f, z), new Vector3(w, 0.02f, d), m);
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        public void Key(float x, float y, float z) => Keys.Add(Group(root, $"Titik Kunci {Keys.Count + 1}", new Vector3(x, y, z)));
        /// <param name="facing">Arah depan pintu dalam derajat: 0 ke +Z, 180 ke -Z.</param>
        public void Locker(float x, float z, float facing)
        {
            var spot = Group(root, $"Titik Loker {Lockers.Count + 1}", new Vector3(x, 0, z));
            spot.localRotation = Quaternion.Euler(0, facing, 0);
            Lockers.Add(spot);
        }

        public void Coin(float x, float z) => Coins.Add(Group(root, $"Titik Koin {Coins.Count + 1}", new Vector3(x, 0, z)));
    }

    static RoomContent[] CreateRooms(GameObject locker, GameObject wardrobe)
    {
        var kayu = Mat("LantaiKayu", 0x6A4B32);
        var keramik = Mat("LantaiKeramik", 0x8E9794, 0, 0.5f);
        var beton = Mat("LantaiBeton", 0x55565A);
        return new[]
        {
            Room(RoomType.Lobi, Mat("LantaiLobi", 0x5E2E2E), locker, Lobby),
            Room(RoomType.KamarAnak, kayu, wardrobe, ChildRoom),
            Room(RoomType.KamarOrangTua, kayu, wardrobe, ParentsRoom),
            Room(RoomType.Dapur, keramik, locker, Kitchen),
            Room(RoomType.RuangKeluarga, kayu, wardrobe, LivingRoom),
            Room(RoomType.KamarMandi, keramik, locker, Bathroom),
            Room(RoomType.Gudang, beton, locker, Storage),
            Room(RoomType.RuangListrik, beton, locker, Electrical),
        };
    }

    static RoomContent Room(RoomType type, Material floor, GameObject locker, Action<RoomSketch> furnish) =>
        SavePart($"Ruang {type}", root =>
        {
            var sketch = new RoomSketch(root);
            furnish(sketch);
            var c = root.gameObject.AddComponent<RoomContent>();
            c.type = type;
            c.floorMaterial = floor;
            c.keySpots = sketch.Keys.ToArray();
            c.lockerSpots = sketch.Lockers.ToArray();
            c.lockerPrefab = locker;
            c.coinSpots = sketch.Coins.ToArray();
        }).GetComponent<RoomContent>();

    // 8 x 8 m
    static void Lobby(RoomSketch r)
    {
        r.Add("Meja Resepsionis", 0, 0, 0, 1.6f, 1.05f, 0.6f, DarkWood);
        r.Add("Pot", -3.5f, 0, 3.5f, 0.5f, 0.5f, 0.5f, White);
        r.Add("Tanaman", -3.5f, 0.5f, 3.5f, 0.6f, 0.8f, 0.6f, Mat("Daun", 0x3E4A2C));
        r.Add("Bangku", 3.5f, 0, -3.5f, 0.7f, 0.45f, 0.7f, Fabric);
    }

    // 8 x 8 m
    static void ChildRoom(RoomSketch r)
    {
        r.Add("Rangka Kasur", 0, 0, 2.85f, 1.2f, 0.35f, 2.1f, Wood);
        r.Add("Kasur", 0, 0.35f, 2.85f, 1.1f, 0.2f, 2f, Mat("SelimutAnak", 0x3F5F86));
        r.Add("Bantal", 0, 0.55f, 3.6f, 0.7f, 0.12f, 0.4f, White);
        r.Add("Lemari", -3.5f, 0, 3.5f, 0.75f, 2f, 0.75f, Wood);
        r.Add("Meja Belajar", 0, 0, -3.55f, 1.4f, 0.75f, 0.65f, Wood);
        r.Add("Kursi", 0, 0, -2.8f, 0.45f, 0.45f, 0.45f, DarkWood);
        r.Add("Kotak Mainan", 3.5f, 0, -3.5f, 0.7f, 0.45f, 0.6f, Mat("Mainan", 0x9A4A3A));
        r.Key(0.4f, 0.95f, -3.4f);
        r.Key(3.5f, 0.65f, -3.4f);
        r.Locker(3.5f, 3.5f, 180);
        r.Coin(1.5f, 1.2f); r.Coin(-1.8f, -1.5f);
    }

    // 12 x 8 m
    static void ParentsRoom(RoomSketch r)
    {
        r.Add("Rangka Kasur", 2, 0, 2.8f, 1.6f, 0.4f, 2.2f, DarkWood);
        r.Add("Kasur", 2, 0.4f, 2.8f, 1.5f, 0.22f, 2.1f, Mat("SelimutIbu", 0x7A4E52));
        r.Add("Bantal", 2, 0.62f, 3.6f, 1.2f, 0.12f, 0.4f, White);
        r.Add("Lemari Besar", -2, 0, 3.5f, 1.5f, 2.2f, 0.7f, DarkWood);
        r.Add("Meja Rias", -2, 0, -3.6f, 1.2f, 0.8f, 0.5f, Wood);
        r.Add("Cermin", -2, 0.8f, -3.82f, 0.9f, 1f, 0.05f, Metal);
        r.Add("Laci", 5.5f, 0, 3.5f, 0.7f, 0.6f, 0.7f, Wood);
        r.Flat("Karpet", 0, 0, 3f, 2f, Mat("Karpet", 0x5B3A3A));
        r.Key(-1.7f, 1f, -3.5f);
        r.Key(5.4f, 0.8f, 3.4f);
        r.Locker(5.5f, -3.5f, 0);
        r.Coin(0, -0.8f); r.Coin(-4f, 0);
    }

    // 8 x 8 m
    static void Kitchen(RoomSketch r)
    {
        r.Add("Kulkas", -3.5f, 0, 3.5f, 0.75f, 1.9f, 0.75f, White);
        r.Add("Kompor", 0, 0, 3.55f, 0.7f, 0.9f, 0.65f, Metal);
        r.Add("Tungku", 0, 0.9f, 3.55f, 0.5f, 0.05f, 0.45f, DarkWood);
        r.Add("Wastafel", 3.5f, 0, 3.5f, 0.75f, 0.9f, 0.75f, Metal);
        r.Add("Meja Makan", 0, 0.7f, -0.3f, 1.8f, 0.08f, 1.1f, Wood);
        foreach (var sx in new[] { -0.8f, 0.8f })
            foreach (var sz in new[] { -0.45f, 0.45f })
                r.Add("Kaki Meja", sx, 0, sz - 0.3f, 0.08f, 0.7f, 0.08f, Wood);
        r.Add("Kursi Kiri", -1.25f, 0, -0.3f, 0.4f, 0.45f, 0.4f, DarkWood);
        r.Add("Kursi Kanan", 1.25f, 0, -0.3f, 0.4f, 0.45f, 0.4f, DarkWood);
        r.Add("Rak Bumbu", -3.6f, 0, -3.6f, 0.6f, 1.6f, 0.6f, Wood);
        r.Key(0.5f, 0.98f, -0.3f);
        r.Key(3.45f, 1.1f, 3.4f);
        r.Locker(3.5f, -3.5f, 0);
        r.Coin(2.2f, 1.6f); r.Coin(-2f, -2f);
    }

    // 12 x 12 m
    static void LivingRoom(RoomSketch r)
    {
        r.Flat("Karpet", 0, 0, 4f, 3.4f, Mat("Karpet", 0x5B3A3A));
        r.Add("Dudukan Sofa", 0, 0, -1.7f, 2.4f, 0.45f, 0.9f, Fabric);
        r.Add("Sandaran Sofa", 0, 0.45f, -2.05f, 2.4f, 0.5f, 0.2f, Fabric);
        r.Add("Meja Kopi", 0, 0, 0, 1.2f, 0.42f, 0.7f, Wood);
        r.Add("Meja TV", 0, 0, 2.1f, 1.8f, 0.5f, 0.5f, DarkWood);
        r.Add("TV", 0, 0.5f, 2.15f, 1.3f, 0.8f, 0.08f, Mat("LayarTV", 0x101214, 0, 0.8f));
        r.Add("Rak Buku", -2, 0, 5.6f, 1.4f, 2f, 0.45f, Wood);
        r.Add("Lemari Pajangan", 2, 0, -5.6f, 1.4f, 1.7f, 0.45f, DarkWood);
        r.Add("Laci Foto", 5.55f, 0, -2, 0.6f, 0.9f, 1.3f, Wood);
        r.Add("Meja Sudut", -5.5f, 0, -5.5f, 0.7f, 0.6f, 0.7f, Wood);
        r.Key(0.3f, 0.62f, 0);
        r.Key(5.4f, 1.1f, -2);
        r.Key(-5.4f, 0.8f, -5.4f);
        r.Locker(5.5f, 5.5f, 180);
        r.Coin(3, 2.5f); r.Coin(-3.2f, 1); r.Coin(3, -3);
    }

    // 4 x 8 m
    static void Bathroom(RoomSketch r)
    {
        r.Add("Bak Mandi", -1.45f, 0, 0, 0.8f, 0.55f, 1.5f, White);
        r.Add("Kloset", 1.55f, 0, 3.55f, 0.5f, 0.45f, 0.6f, White);
        r.Add("Tangki", 1.55f, 0.45f, 3.78f, 0.5f, 0.45f, 0.18f, White);
        r.Add("Wastafel", 1.55f, 0, -3.55f, 0.6f, 0.85f, 0.6f, White);
        r.Add("Keranjang", -1.6f, 0, -3.6f, 0.45f, 0.6f, 0.45f, Wood);
        r.Key(1.5f, 1.05f, -3.45f);
        r.Key(-1.3f, 0.75f, 0);
        r.Locker(-1.5f, 3.5f, 180);
        r.Coin(0.5f, 1.2f);
    }

    // 8 x 8 m
    static void Storage(RoomSketch r)
    {
        var kardus = Mat("Kardus", 0x8A6A45);
        r.Add("Rak Besi", 0, 0, 3.55f, 1.5f, 2f, 0.6f, Metal);
        r.Add("Rak Besi", 0, 0, -3.55f, 1.5f, 2f, 0.6f, Metal);
        r.Add("Kardus Besar", -3.5f, 0, 3.5f, 0.75f, 0.7f, 0.75f, kardus);
        r.Add("Kardus Kecil", -3.5f, 0.7f, 3.5f, 0.5f, 0.45f, 0.5f, kardus);
        r.Add("Kardus", 3.5f, 0, -3.5f, 0.7f, 0.6f, 0.7f, kardus);
        r.Add("Peti", -0.2f, 0, 0, 1.3f, 0.7f, 0.9f, Wood);
        r.Key(3.4f, 0.8f, -3.4f);
        r.Key(-0.2f, 0.9f, 0);
        r.Locker(3.5f, 3.5f, 180);
        r.Locker(-3.5f, -3.5f, 0);
        r.Coin(2, 1.5f); r.Coin(-2, -1.8f);
    }

    // 8 x 8 m
    static void Electrical(RoomSketch r)
    {
        r.Add("Panel Listrik", 0, 0, 3.65f, 1.5f, 2f, 0.4f, Metal);
        r.Add("Lampu Panel", 0.4f, 1.6f, 3.43f, 0.12f, 0.12f, 0.04f, Mat("LampuPanel", 0xFF4020, 0, 0.3f, 3f));
        r.Add("Genset", 0, 0, -0.4f, 1.5f, 1f, 0.9f, Mat("Genset", 0x7A6A2C, 0.4f, 0.3f));
        r.Add("Gulungan Kabel", -3.5f, 0, -3.5f, 0.7f, 0.6f, 0.7f, DarkWood);
        r.Add("Meja Kerja", 3.55f, 0, 0, 0.7f, 0.85f, 1.4f, Wood);
        r.Key(-3.4f, 0.8f, -3.4f);
        r.Key(3.45f, 1.05f, 0);
        r.Locker(3.5f, 3.5f, 180);
        r.Coin(-2, 1.5f); r.Coin(2, -2);
    }
}
