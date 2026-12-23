using System;
using System.Collections.Generic;
using SeventhFloor;
using Unity.AI.Navigation;
using UnityEditor;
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

        /// <summary>
        /// Perabot dari model. w, h, d adalah ukuran collider; model dipaskan ke sana,
        /// dan tingginya boleh sampai top (misalnya sandaran kursi).
        /// </summary>
        public void Put(string model, float x, float y, float z, float w, float h, float d, float yaw = 0f, float top = 0f, bool solid = true)
        {
            var box = Box(furniture, model, new Vector3(x, y + h / 2, z), new Vector3(w, h, d), DarkWood);
            if (!solid) UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>());
            var holder = Group(root, model + " (model)", new Vector3(x, y, z));
            var body = Group(holder, "Putar");
            body.localRotation = Quaternion.Euler(0, yaw, 0);
            bool custom = AssetDatabase.LoadAssetAtPath<GameObject>($"{Floor7Art.Root}/Custom/{model}.fbx") != null;
            var go = custom ? Part(model, null, body) : null;
            if (!custom)
            {
                var prefab = Floor7Art.Model(model);
                // Tanpa model, kotaknya dibiarkan terlihat supaya tidak ada penghalang gaib.
                if (prefab == null) { UnityEngine.Object.DestroyImmediate(holder.gameObject); return; }
                go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, body);
            }
            Hidden(box);
            var b = LocalBounds(go, holder);
            float max = Mathf.Max(top, h);
            float fit = Mathf.Min(w / b.size.x, max / b.size.y, d / b.size.z);
            // Sedikit peregangan per sumbu boleh, supaya model mengisi collidernya.
            holder.localScale = new Vector3(
                Mathf.Min(w / b.size.x, fit * 1.2f), Mathf.Min(max / b.size.y, fit * 1.2f), Mathf.Min(d / b.size.z, fit * 1.2f));
            body.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
        }

        /// <summary>Hiasan kecil tanpa collider.</summary>
        public void Decor(string model, float x, float y, float z, float w, float h, float d, float yaw = 0f) => Put(model, x, y, z, w, h, d, yaw, 0f, false);

        static Bounds LocalBounds(GameObject go, Transform space)
        {
            var filters = go.GetComponentsInChildren<MeshFilter>();
            bool first = true;
            Bounds b = default;
            foreach (var f in filters)
            {
                var m = space.worldToLocalMatrix * f.transform.localToWorldMatrix;
                var mb = f.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var p = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                    if (first) { b = new Bounds(p, Vector3.zero); first = false; }
                    else b.Encapsulate(p);
                }
            }
            return b;
        }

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
        Material Floor(string name, string surface, float r, float g, float b, float meter) =>
            Floor7Art.Surface("Lantai" + name, surface, new Color(r, g, b), meter, true, "cobblestone_floor_08");
        var kayu = Floor("Kayu", "wood_floor_worn", 0.62f, 0.55f, 0.5f, 2f);
        var laminasi = Floor("Laminasi", "laminate_floor_02", 0.6f, 0.52f, 0.46f, 2f);
        var dapur = Floor("Dapur", "floor_tiles_06", 0.9f, 0.88f, 0.82f, 1.6f);
        var keramik = Floor("Keramik", "worn_tile_floor", 1f, 1f, 1f, 1.6f);
        var beton = Floor("Beton", "concrete_floor_worn_001", 0.8f, 0.8f, 0.82f, 2.5f);
        return new[]
        {
            Room(RoomType.Lobi, Floor("Lobi", "dirty_carpet", 1f, 0.5f, 0.46f, 2f), locker, Lobby),
            Room(RoomType.KamarAnak, kayu, wardrobe, ChildRoom),
            Room(RoomType.KamarOrangTua, kayu, wardrobe, ParentsRoom),
            Room(RoomType.Dapur, dapur, locker, Kitchen),
            Room(RoomType.RuangKeluarga, laminasi, wardrobe, LivingRoom),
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
        r.Put("metal_office_desk", 0, 0, 0, 1.6f, 0.78f, 0.75f, 180);
        r.Put("potted_plant_04", -3.5f, 0, 3.5f, 0.6f, 0.95f, 0.6f);
        r.Put("Ottoman_01", 3.5f, 0, -3.5f, 0.75f, 0.5f, 0.6f);
        r.Decor("standing_picture_frame_01", 0.5f, 0.78f, 0.1f, 0.2f, 0.25f, 0.12f, 160);

    }

    // 8 x 8 m
    static void ChildRoom(RoomSketch r)
    {
        r.Put("kasur", 0, 0, 2.85f, 1.2f, 0.55f, 2.1f, 180, 1f);
        r.Put("painted_wooden_cabinet_02", -3.5f, 0, 3.5f, 0.75f, 1.95f, 0.6f, 180);
        r.Put("SchoolDesk_01", 0, 0, -3.5f, 0.95f, 0.82f, 0.7f);
        r.Put("SchoolChair_01", 0, 0, -2.85f, 0.45f, 0.45f, 0.5f, 180, 0.95f);
        r.Put("wooden_crate_02", 3.5f, 0, -3.5f, 0.75f, 0.4f, 0.45f);
        r.Decor("rubber_duck_toy", 3.05f, 0, -3.0f, 0.2f, 0.28f, 0.28f, 30);
        r.Decor("cardboard_box_01", 0.95f, 0, 3.65f, 0.4f, 0.3f, 0.45f, 12);
        r.Key(0.25f, 1f, -3.4f);
        r.Key(3.5f, 0.6f, -3.4f);
        r.Locker(3.5f, 3.5f, 180);
        r.Coin(1.5f, 1.2f); r.Coin(-1.8f, -1.5f);
    }

    // 12 x 8 m
    static void ParentsRoom(RoomSketch r)
    {
        r.Put("GothicBed_01", 2, 0, 2.8f, 1.6f, 0.6f, 2.15f, 180, 1.6f);
        r.Put("GothicCabinet_01", -2, 0, 3.45f, 1.5f, 2.2f, 0.8f, 180);
        r.Put("chinese_console_table", -2, 0, -3.65f, 1.4f, 0.75f, 0.4f);
        r.Decor("ornate_mirror_01", -2, 1.0f, -3.86f, 0.7f, 1f, 0.05f);
        r.Put("side_table_01", 5.5f, 0, 3.5f, 0.6f, 0.6f, 0.5f, 180);
        r.Put("vintage_grandfather_clock_01", -5.5f, 0, 3.6f, 0.62f, 2.15f, 0.42f, 180);
        r.Decor("brass_candleholders", -2.45f, 0.75f, -3.65f, 0.35f, 0.4f, 0.3f);
        r.Flat("Karpet", 0, 0, 3f, 2f, Floor7Art.Surface("Karpet", "floral_jacquard", new Color(0.5f, 0.24f, 0.22f), 1f, true));
        r.Key(-1.7f, 0.95f, -3.6f);
        r.Key(5.4f, 0.8f, 3.4f);
        r.Locker(5.5f, -3.5f, 0);
        r.Coin(0, -0.8f); r.Coin(-4f, 0);
    }

    // 8 x 8 m
    static void Kitchen(RoomSketch r)
    {
        r.Put("kulkas", -3.5f, 0, 3.5f, 0.75f, 1.9f, 0.75f, 180);
        r.Put("electric_stove", 0, 0, 3.55f, 0.62f, 0.9f, 0.65f, 180);
        r.Decor("brass_pot_01", 0.12f, 0.9f, 3.6f, 0.27f, 0.26f, 0.27f);
        r.Put("wastafel_dapur", 3.5f, 0, 3.5f, 0.75f, 0.88f, 0.74f, 180, 1.13f);
        r.Put("dining_table", 0, 0, -0.3f, 1.8f, 0.78f, 1.1f);
        r.Put("painted_wooden_chair_02", -1.25f, 0, -0.3f, 0.45f, 0.45f, 0.45f, 90, 1f);
        r.Put("painted_wooden_chair_02", 1.25f, 0, -0.3f, 0.45f, 0.45f, 0.45f, 250, 1f);
        r.Put("painted_wooden_cabinet", -3.55f, 0, -3.6f, 0.7f, 0.95f, 0.5f);
        r.Decor("wooden_bucket_02", 0.75f, 0, 3.7f, 0.35f, 0.28f, 0.35f);
        r.Key(0.5f, 0.95f, -0.3f);
        r.Key(3.45f, 1.05f, 3.35f);
        r.Locker(3.5f, -3.5f, 0);
        r.Coin(2.2f, 1.6f); r.Coin(-2f, -2f);
    }

    // 12 x 12 m
    static void LivingRoom(RoomSketch r)
    {
        r.Flat("Karpet", 0, 0, 4f, 3.4f, Floor7Art.Surface("Karpet", "floral_jacquard", new Color(0.5f, 0.24f, 0.22f), 1f, true));
        r.Put("Sofa_01", 0, 0, -1.75f, 2.2f, 0.5f, 0.95f, 0, 1.05f);
        r.Put("CoffeeTable_01", 0, 0, 0, 1.2f, 0.42f, 0.75f);
        r.Put("modern_wooden_cabinet", 0, 0, 2.1f, 1.8f, 0.5f, 0.5f, 180);
        r.Put("Television_01", 0, 0.5f, 2.1f, 0.75f, 0.58f, 0.5f, 180);
        r.Put("wooden_bookshelf_worn", -2, 0, 5.6f, 1.4f, 2.05f, 0.55f, 180);
        foreach (var (bx, by) in new[] { (-1.7f, 0.42f), (-2.3f, 0.79f), (-1.75f, 1.16f), (-2.25f, 1.53f) })
            r.Decor("buku", bx, by, 5.6f, 0.58f, 0.25f, 0.17f, 180);
        r.Put("chinese_cabinet", 2, 0, -5.6f, 0.95f, 2f, 0.45f);
        r.Put("vintage_wooden_drawer_01", 5.5f, 0, -2, 0.75f, 0.85f, 1.3f, 270);
        r.Put("small_wooden_table_01", -5.45f, 0, -5.55f, 0.75f, 0.5f, 0.45f);
        r.Key(0.3f, 0.6f, 0);
        r.Key(5.4f, 1.05f, -2.3f);
        r.Key(-5.4f, 0.7f, -5.4f);
        r.Locker(5.5f, 5.5f, 180);
        r.Coin(3, 2.5f); r.Coin(-3.2f, 1); r.Coin(3, -3);
    }

    // 4 x 8 m
    static void Bathroom(RoomSketch r)
    {
        r.Put("bak_mandi", -1.45f, 0, 0, 0.8f, 0.55f, 1.5f, 0, 0.8f);
        r.Put("kloset", 1.55f, 0, 3.5f, 0.45f, 0.45f, 0.75f, 180, 0.92f);
        r.Put("wastafel", 1.55f, 0, -3.6f, 0.6f, 0.85f, 0.52f, 0, 1.08f);
        r.Decor("ornate_mirror_01", 1.55f, 1.25f, -3.87f, 0.45f, 0.65f, 0.04f);
        r.Put("wooden_bucket_02", -1.6f, 0, -3.6f, 0.45f, 0.35f, 0.45f);
        r.Key(1.5f, 1.05f, -3.4f);
        r.Key(-1.3f, 0.75f, 0);
        r.Locker(-1.5f, 3.5f, 180);
        r.Coin(0.5f, 1.2f);
    }

    // 8 x 8 m
    static void Storage(RoomSketch r)
    {
        r.Put("steel_frame_shelves_01", 0, 0, 3.6f, 1.3f, 2.1f, 0.5f, 180);
        r.Put("steel_frame_shelves_01", 0, 0, -3.6f, 1.3f, 2.1f, 0.5f);
        r.Decor("cardboard_box_01", -0.25f, 1.1f, 3.6f, 0.4f, 0.32f, 0.36f, 90);
        r.Decor("metal_toolbox", 0.3f, 0.6f, -3.6f, 0.4f, 0.32f, 0.3f);
        r.Decor("cardboard_box_01", -0.3f, 1.1f, -3.6f, 0.42f, 0.3f, 0.34f, 90);
        r.Put("cardboard_box_01", -3.5f, 0, 3.5f, 0.75f, 0.55f, 0.75f, 90);
        r.Put("cardboard_box_01", -3.45f, 0.55f, 3.5f, 0.5f, 0.4f, 0.5f);
        r.Put("cardboard_box_01", 3.5f, 0, -3.5f, 0.7f, 0.55f, 0.7f);
        r.Put("wooden_ladder_02", -3.45f, 0, 0, 0.65f, 1.75f, 0.9f, 90);
        r.Put("wooden_crate_01", -0.2f, 0, 0, 1.3f, 0.6f, 0.75f);
        r.Key(3.4f, 0.75f, -3.4f);
        r.Key(-0.2f, 0.8f, 0);
        r.Locker(3.5f, 3.5f, 180);
        r.Locker(-3.5f, -3.5f, 0);
        r.Coin(2, 1.5f); r.Coin(-2, -1.8f);
    }

    // 8 x 8 m
    static void Electrical(RoomSketch r)
    {
        foreach (var px in new[] { -0.52f, 0f, 0.52f })
            r.Put("utility_box_01", px, 0, 3.65f, 0.5f, 1.3f, 0.42f, 180);
        r.Put("portable_generator", 0, 0, -0.4f, 1.2f, 0.9f, 0.85f);
        r.Put("wooden_crate_02", -3.5f, 0, -3.5f, 0.75f, 0.42f, 0.5f);
        r.Decor("metal_toolbox", -3.65f, 0.42f, -3.6f, 0.35f, 0.3f, 0.26f, 20);
        r.Put("metal_office_desk", 3.5f, 0, 0, 0.75f, 0.8f, 1.45f, 270);
        r.Add("Lampu Panel", 0.4f, 1.36f, 3.5f, 0.06f, 0.06f, 0.06f, Mat("LampuPanel", 0xFF4020, 0, 0.3f, 3f));
        r.Key(-3.3f, 0.65f, -3.4f);
        r.Key(3.45f, 1f, 0);
        r.Locker(3.5f, 3.5f, 180);
        r.Coin(-2, 1.5f); r.Coin(2, -2);
    }
}
