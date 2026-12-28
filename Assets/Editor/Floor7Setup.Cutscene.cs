using System;
using System.Collections.Generic;
using System.Linq;
using SeventhFloor;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Kamar, lorong, lift, dan ketiga scene cerita. Semuanya dibuat ulang tiap kali dijalankan.</summary>
public static partial class Floor7Setup
{
    const float RoomX = 2.6f, RoomZ = 2.4f, RoomTop = 2.75f;
    /// <summary>Tengah jendela dan tengah bukaan pintu di sumbu X.</summary>
    const float WindowX = -1.25f, OpeningX = 1.05f;

    static Material PlainWall => Floor7Art.Surface("DindingKamar", "beige_wall_001", new Color(0.78f, 0.7f, 0.6f), 2.2f, true, "castle_wall_slates");
    static Material HallWall => Floor7Art.Surface("DindingLorong", "beige_wall_001", new Color(0.92f, 0.87f, 0.78f), 2.2f, true, "castle_wall_slates");
    static Material CleanCeiling => Floor7Art.Surface("PlafonRumah", "plastered_wall_04", new Color(1.2f, 1.16f, 1.08f), 3f, true, "castle_wall_slates");

    [MenuItem("Floor7/6. Siapkan Cutscene dan Ending")]
    public static void SetupCutscenes()
    {
        IntroScene();
        InterludeScene();
        EndingScene();
        Floor7Build.SetScenes();
        AssetDatabase.SaveAssets();
        Debug.Log("Floor7: cutscene siap.");
    }

    // ---------- Ibu ----------

    static MotherPose Mother(Transform parent, Vector3 seat, float yaw)
    {
        const string dir = "Assets/Art/Ibu";
        // Berkas yang diimpor sebelum aturan rangkanya ada harus diimpor ulang sekali.
        if (((ModelImporter)AssetImporter.GetAtPath($"{dir}/ibu.fbx")).animationType != ModelImporterAnimationType.Generic)
            AssetDatabase.ImportAsset($"{dir}/ibu.fbx", ImportAssetOptions.ForceUpdate);
        var root = Group(parent, "Ibu", seat);
        root.localRotation = Quaternion.Euler(0, yaw, 0);
        var body = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/ibu.fbx"), root);
        var skin = Mat("KulitIbu", 0xFFFFFF, 0, 0.32f);
        skin.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/ibu_kulit.png"));
        foreach (var r in body.GetComponentsInChildren<Renderer>())
        {
            r.sharedMaterials = r.sharedMaterials.Select(m =>
                m.name.StartsWith("KulitIbu") ? skin
                : m.name.StartsWith("RambutIbu") ? Mat("RambutIbu", 0x1C1816, 0, 0.35f)
                : m.name.StartsWith("KainDaster") ? Floor7Art.Surface("KainDaster", "floral_jacquard", new Color(1.2f, 0.56f, 0.48f), 0.34f, false)
                : Floor7Art.Surface("KainSelendang", "rough_linen", new Color(0.78f, 0.64f, 0.45f), 0.26f, false)).ToArray();
            if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = true;
        }
        var bones = body.GetComponentsInChildren<Transform>();
        var pose = root.gameObject.AddComponent<MotherPose>();
        pose.chest = bones.First(b => b.name == "Dada");
        pose.neck = bones.First(b => b.name == "Leher");
        pose.head = bones.First(b => b.name == "Kepala");
        return pose;
    }

    // ---------- Kamar ----------

    class Bedroom
    {
        public MotherPose Mother;
        public Light Sun, ShadowLamp, Bounce, FloorLight;
        public Transform Photo, Fallen, Food;
        public GameObject Crack;
        public float Table;
    }

    /// <summary>Kamar Ibu. Jendela di +Z, pintu di -Z; Ibu duduk di tepi ranjang menghadap jendela.</summary>
    static Bedroom BuildBedroom(Transform root, bool night)
    {
        var set = new Bedroom();
        const float t = 0.12f, sill = 0.95f, ww = 1.5f, wh = 1.3f, dw = 1.15f, dh = 2.06f;
        Material wall = PlainWall, wood = Skirting;
        var floor = Floor7Art.Surface("LantaiKamarIbu", "wood_floor_worn", new Color(0.52f, 0.57f, 0.5f), 2f, true, "cobblestone_floor_08");
        Box(root, "Lantai", new Vector3(0, -0.05f, 0), new Vector3(RoomX * 2 + 0.3f, 0.1f, RoomZ * 2 + 0.3f), floor);
        Box(root, "Plafon", new Vector3(0, RoomTop + 0.05f, 0), new Vector3(RoomX * 2 + 0.3f, 0.1f, RoomZ * 2 + 0.3f), CleanCeiling);
        void Wall(string name, float x0, float x1, float y0, float y1, float z) =>
            Box(root, name, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, z), new Vector3(x1 - x0, y1 - y0, t), wall);
        float n = RoomZ + t / 2, s = -RoomZ - t / 2;
        Wall("Utara Kiri", -RoomX - t, WindowX - ww / 2, 0, RoomTop, n);
        Wall("Utara Kanan", WindowX + ww / 2, RoomX + t, 0, RoomTop, n);
        Wall("Utara Bawah", WindowX - ww / 2, WindowX + ww / 2, 0, sill, n);
        Wall("Utara Atas", WindowX - ww / 2, WindowX + ww / 2, sill + wh, RoomTop, n);
        Wall("Selatan Kiri", -RoomX - t, OpeningX - dw / 2, 0, RoomTop, s);
        Wall("Selatan Kanan", OpeningX + dw / 2, RoomX + t, 0, RoomTop, s);
        Wall("Selatan Atas", OpeningX - dw / 2, OpeningX + dw / 2, dh, RoomTop, s);
        foreach (int side in new[] { -1, 1 })
        {
            Box(root, "Sisi", new Vector3(side * (RoomX + t / 2), RoomTop / 2, 0), new Vector3(t, RoomTop, RoomZ * 2), wall);
            Box(root, "Lis Sisi", new Vector3(side * (RoomX - 0.01f), 0.06f, 0), new Vector3(0.02f, 0.12f, RoomZ * 2), wood);
        }
        Box(root, "Lis Utara", new Vector3(0, 0.06f, RoomZ - 0.01f), new Vector3(RoomX * 2, 0.12f, 0.02f), wood);
        Box(root, "Lis Selatan", new Vector3((-RoomX + OpeningX - dw / 2) / 2, 0.06f, -RoomZ + 0.01f), new Vector3(OpeningX - dw / 2 + RoomX, 0.12f, 0.02f), wood);
        Part("jendela", "Kusen", root, new Vector3(WindowX, sill, n));
        foreach (var (part, x) in new[] { ("Batang", 0f), ("Kanan", -0.80f), ("Kiri", 0.86f) })
            Part("tirai", part, root, new Vector3(WindowX + x, sill + wh + 0.17f, RoomZ - 0.13f));

        // Langit di luar tidak ikut menghalangi cahaya matahari.
        var sky = GameObject.CreatePrimitive(PrimitiveType.Quad);
        sky.name = "Langit";
        sky.transform.SetParent(root, false);
        sky.transform.localPosition = new Vector3(WindowX - 0.6f, 1.9f, RoomZ + 3.2f);
        sky.transform.localScale = new Vector3(9.6f, 6f, 1f);
        Object.DestroyImmediate(sky.GetComponent<Collider>());
        var skyMat = Unlit(night ? "LangitMalam" : "LangitSenja", 0xFFFFFF);
        skyMat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Surfaces/langit/{(night ? "malam" : "senja")}.png"));
        skyMat.SetColor("_BaseColor", Color.white * (night ? 1.7f : 0.95f));
        sky.GetComponent<Renderer>().sharedMaterial = skyMat;
        sky.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        var r = new RoomSketch(root);
        void Thing(string model, float x, float y, float z, float w, float h, float d, float yaw = 0f, float top = 0f) { r.Sealed = true; r.Put(model, x, y, z, w, h, d, yaw, top); }
        Thing("GothicBed_01", -1.5f, 0, 0.75f, 2.15f, 0.6f, 1.6f, 90, 1.6f);
        Thing("painted_wooden_nightstand", -2.3f, 0, -0.42f, 0.5f, 0.62f, 0.5f, 90);
        r.Small("alarm_clock_01", -2.28f, 0.625f, -0.5f, 70, 0.9f);
        if (!night) r.Small("vintage_oil_lamp", -2.36f, 0.625f, -0.3f, 0, 0.62f);
        Thing("dining_table", 2.19f, 0, 0.55f, 0.8f, 0.74f, 1.3f, 90);
        Thing("painted_wooden_chair_02", 1.55f, 0, 0.85f, 0.45f, 0.45f, 0.45f, 105, 1f);
        Thing("GothicCommode_01", 2.32f, 0, 1.95f, 0.5f, 1f, 0.8f, 270);
        r.Small("antique_ceramic_vase_01", 2.32f, 1.01f, 1.95f, 0, 0.8f);
        Thing("Rockingchair_01", 0.65f, 0, 1.95f, 0.65f, 0.45f, 0.85f, 205, 1.05f);
        r.Real("wicker_basket_02", 2.2f, 0, -0.55f, 20, 1.1f);
        r.Real("vintage_suitcase#_02", 2.15f, 0, -1.95f, 300, 0.9f);
        r.Hang(() => r.Decor("hanging_picture_frame_01", 2.55f, 1.55f, -0.7f, 0.05f, 0.5f, 0.4f, 270));
        r.Settle();
        r.Flat("Karpet", 0.35f, -0.35f, 2.2f, 1.6f, Floor7Art.Surface("Karpet", "floral_jacquard", new Color(0.5f, 0.24f, 0.22f), 1f, true));

        // Makan malam yang sudah menunggu.
        set.Table = root.Find("dining_table (model)").GetComponentsInChildren<Renderer>().Max(x => x.bounds.max.y);
        set.Food = Group(root, "Hidangan", new Vector3(2.13f, set.Table, 0.70f));
        Part("hidangan", "Piring", set.Food);
        Part("hidangan", "Tudung", set.Food, new Vector3(0, 0.004f, 0));
        Part("hidangan", "Gelas", set.Food, new Vector3(-0.13f, 0, -0.28f));
        Part("hidangan", "Air", set.Food, new Vector3(-0.13f, 0, -0.28f));
        Part("hidangan", "Obat", set.Food, new Vector3(-0.02f, 0, -0.40f), 60);

        set.Photo = Group(root, "Foto Berdua", new Vector3(2.2f, set.Table, 0.10f));
        set.Photo.localScale = Vector3.one * 0.38f;
        set.Photo.localRotation = Quaternion.Euler(0, 258, 0) * Quaternion.Euler(-11, 0, 0);
        Part("bingkai", "Bingkai", set.Photo);
        var picture = Mat("FotoBerdua", 0xFFFFFF, 0, 0.45f);
        picture.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Surfaces/foto/foto_berdua.jpg"));
        Part("bingkai", "Foto", set.Photo).GetComponent<Renderer>().sharedMaterial = picture;
        var crack = GameObject.CreatePrimitive(PrimitiveType.Quad);
        crack.name = "Kaca Retak";
        crack.transform.SetParent(set.Photo, false);
        crack.transform.localPosition = new Vector3(0, 0.31f, 0.027f);
        crack.transform.localRotation = Quaternion.Euler(0, 180, 0);
        crack.transform.localScale = new Vector3(0.44f, 0.56f, 1f);
        Object.DestroyImmediate(crack.GetComponent<Collider>());
        var shards = Mat("FotoRetak", 0xFFFFFF, 0, 0.75f);
        shards.CopyPropertiesFromMaterial(Floor7Art.Glass($"{MaterialDir}/FotoRetak.mat"));
        shards.SetColor("_BaseColor", Color.white);
        shards.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Surfaces/foto/retak_foto.png"));
        crack.GetComponent<Renderer>().sharedMaterial = shards;
        crack.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        set.Crack = crack;
        set.Fallen = Group(root, "Foto Jatuh", new Vector3(1.52f, 0.012f, -0.12f));
        set.Fallen.localRotation = Quaternion.Euler(0, 232, 0) * Quaternion.Euler(-90, 0, 0);

        set.Mother = Mother(root, new Vector3(-1.1f, 0.60f, 1.23f), 0);

        // Matahari rendah dari kiri jendela, jatuh ke meja makan. Malamnya cahaya bulan dari arah yang sama.
        var center = new Vector3(WindowX, sill + wh / 2, RoomZ);
        var ray = (new Vector3(2.2f, 0.78f, 0.45f) - center).normalized;
        set.Sun = SpotLight(root, night ? "Bulan" : "Matahari", center - ray * 5f, ray, 30f, 15f, night ? 120f : 260f, night ? new Color(0.55f, 0.68f, 1f) : new Color(1f, 0.6f, 0.32f));
        var glow = PointLight(root, "Cahaya Langit", new Vector3(-0.95f, 1.75f, 1.75f), 6.5f, night ? 0.9f : 1.3f, night ? new Color(0.42f, 0.54f, 0.9f) : new Color(1f, 0.66f, 0.55f));
        glow.shadows = LightShadows.Soft;
        // Pantulan cahaya dari sisi ruangan yang tidak terlihat, supaya punggung Ibu tidak hitam pekat.
        set.Bounce = PointLight(root, "Pantulan", new Vector3(0.7f, 1.9f, -1.3f), 6.5f, night ? 0.8f : 2.6f, night ? new Color(0.5f, 0.6f, 0.95f) : new Color(1f, 0.74f, 0.55f));
        set.FloorLight = SpotLight(root, "Cahaya Lantai", new Vector3(0.2f, 1.7f, 0.9f), new Vector3(1.32f, -1.67f, -1.0f), 34f, 5f, 26f, new Color(1f, 0.62f, 0.36f));
        set.FloorLight.enabled = night;
        if (night) { set.FloorLight.color = new Color(0.55f, 0.68f, 1f); set.FloorLight.intensity = 9f; }
        set.ShadowLamp = SpotLight(root, "Lampu Bayangan", new Vector3(-1.05f, 1.22f, 2.0f), Vector3.back, 88f, 9f, 55f, new Color(1f, 0.55f, 0.28f));
        set.ShadowLamp.enabled = false;
        return set;
    }

    static Light SpotLight(Transform parent, string name, Vector3 at, Vector3 direction, float angle, float range, float intensity, Color color)
    {
        var l = Group(parent, name, at).gameObject.AddComponent<Light>();
        l.transform.localRotation = Quaternion.LookRotation(direction);
        l.type = LightType.Spot;
        l.spotAngle = angle;
        l.innerSpotAngle = angle * 0.7f;
        l.range = range;
        l.intensity = intensity;
        l.color = color;
        l.shadows = LightShadows.Soft;
        return l;
    }

    static Light PointLight(Transform parent, string name, Vector3 at, float range, float intensity, Color color)
    {
        var l = Group(parent, name, at).gameObject.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = range;
        l.intensity = intensity;
        l.color = color;
        l.shadows = LightShadows.None;
        return l;
    }

    // ---------- Lift ----------

    static TextMeshPro Sign(Transform parent, string name, string content, Vector3 at, float size, Color color, Vector2 box)
    {
        var t = new GameObject(name).AddComponent<TextMeshPro>();
        t.transform.SetParent(parent, false);
        t.transform.localPosition = at;
        t.rectTransform.sizeDelta = box;
        t.font = Sans;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.text = content;
        return t;
    }

    /// <summary>Kabin dengan pintu di +Z. Di panelnya hanya ada lantai 1 sampai 6 dan lantai dasar.</summary>
    static LiftCabin BuildCabin(Transform parent, Vector3 at, float yaw)
    {
        var root = Group(parent, "Kabin", at);
        root.localRotation = Quaternion.Euler(0, yaw, 0);
        foreach (var part in new[] { "Dinding", "Lantai", "Plafon", "Pegangan", "Panel", "Angka" }) Part("kabin", part, root);
        for (int i = 1; i <= 6; i++) Part("kabin", $"Tombol{i}", root);
        var cabin = root.gameObject.AddComponent<LiftCabin>();
        cabin.groundButton = Part("kabin", "TombolLD", root).GetComponent<Renderer>();
        cabin.litButton = Mat("TombolLiftNyala", 0xFF7A1C, 0, 0.4f, 0.95f);
        cabin.lampGlass = Part("kabin", "Lampu", root).GetComponent<Renderer>();
        cabin.lampGlass.sharedMaterial = Mat("LampuLift", 0xFFF0D8, 0, 0.2f, 2.2f);
        cabin.lampGlass.shadowCastingMode = ShadowCastingMode.Off;
        cabin.leftDoor = Part("kabin", "Daun", root, new Vector3(-0.278f, 0, 0.82f)).transform;
        cabin.rightDoor = Part("kabin", "Daun", root, new Vector3(0.278f, 0, 0.82f)).transform;
        cabin.leftDoor.name = "Daun Kiri";
        cabin.rightDoor.name = "Daun Kanan";

        var amber = new Color(1f, 0.56f, 0.16f);
        cabin.indicator = Sign(root, "Angka Lantai", "4", new Vector3(0, 2.163f, 0.734f), 1.05f, amber, new Vector2(0.29f, 0.1f));
        var ink = new Color(0.16f, 0.14f, 0.12f);
        for (int i = 0; i < 6; i++) Sign(root, $"Angka {i + 1}", $"{i + 1}", new Vector3(0.70f + (i % 2 == 0 ? -0.038f : 0.038f), 1.18f + i / 2 * 0.082f, 0.7655f), 0.2f, ink, new Vector2(0.04f, 0.04f));
        Sign(root, "Angka LD", "LD", new Vector3(0.70f, 1.085f, 0.7655f), 0.16f, ink, new Vector2(0.04f, 0.04f));

        cabin.lamp = PointLight(root, "Cahaya Lampu", new Vector3(0, 1.98f, -0.05f), 5f, 2.6f, new Color(1f, 0.9f, 0.76f));
        cabin.lamp.shadows = LightShadows.Soft;
        // Pintu dan bingkainya memakai baja yang sama dengan dindingnya, sedikit lebih gelap.
        var steel = Floor7Art.Surface("PintuLift", "baja_sikat", new Color(0.6f, 0.61f, 0.63f), 1.1f, false, "castle_wall_slates");
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            if (!r.name.StartsWith("Tombol")) r.sharedMaterials = r.sharedMaterials.Select(m => m == Metal ? steel : m).ToArray();
        cabin.panelGlow = PointLight(root, "Pendar Angka", new Vector3(0, 2.12f, 0.62f), 1.6f, 0.22f, amber);
        cabin.motor = root.gameObject.AddComponent<AudioSource>();
        cabin.motor.clip = Clip("MotorLift.wav");
        cabin.motor.loop = true;
        cabin.motor.playOnAwake = false;
        cabin.motor.volume = 0.6f;
        return cabin;
    }

    /// <summary>Dinding kabin untuk pemain yang berjalan sendiri di adegan terakhir.</summary>
    static void Solidify(LiftCabin cabin)
    {
        foreach (var (at, size) in new[]
        {
            (new Vector3(0, -0.05f, 0), new Vector3(1.9f, 0.1f, 1.9f)), (new Vector3(0, 1.1f, -0.86f), new Vector3(1.8f, 2.2f, 0.12f)),
            (new Vector3(-0.91f, 1.1f, 0), new Vector3(0.12f, 2.2f, 1.8f)), (new Vector3(0.91f, 1.1f, 0), new Vector3(0.12f, 2.2f, 1.8f)),
            (new Vector3(-0.7f, 1.1f, 0.83f), new Vector3(0.3f, 2.2f, 0.12f)), (new Vector3(0.7f, 1.1f, 0.83f), new Vector3(0.3f, 2.2f, 0.12f)),
        })
        {
            var c = cabin.gameObject.AddComponent<BoxCollider>();
            c.center = at;
            c.size = size;
        }
    }

    // ---------- Lorong ----------

    /// <summary>Lorong apartemen yang masih rapi. Liftnya di z = 0, kamera datang dari -Z.</summary>
    static LiftCabin BuildHall(Transform root)
    {
        const float half = 1.25f, top = 2.6f, length = 10f;
        var wall = HallWall;
        float mid = -length / 2;
        Box(root, "Lantai", new Vector3(0, -0.05f, mid), new Vector3(half * 2 + 0.3f, 0.1f, length), Floor7Art.Surface("KarpetLorong", "dirty_carpet", new Color(1.1f, 0.62f, 0.52f), 2f, true, "cobblestone_floor_08"));
        Box(root, "Plafon", new Vector3(0, top + 0.05f, mid), new Vector3(half * 2 + 0.3f, 0.1f, length), CleanCeiling);
        Box(root, "Ujung", new Vector3(0, top / 2, -length), new Vector3(half * 2 + 0.3f, top, 0.1f), wall);
        foreach (int s in new[] { -1, 1 })
        {
            Box(root, "Dinding", new Vector3(s * (half + 0.05f), top / 2, mid), new Vector3(0.1f, top, length), wall);
            Box(root, "Lis Bawah", new Vector3(s * (half - 0.01f), 0.07f, mid), new Vector3(0.025f, 0.14f, length), Skirting);
            Box(root, "Lis Tengah", new Vector3(s * (half - 0.008f), 0.98f, mid), new Vector3(0.02f, 0.05f, length), Skirting);
            Box(root, "Sisi Lift", new Vector3(s * (0.58f + (half - 0.58f) / 2), top / 2, 0.05f), new Vector3(half - 0.58f, top, 0.1f), wall);
        }
        Box(root, "Atas Lift", new Vector3(0, (top + 2.06f) / 2, 0.05f), new Vector3(1.16f, top - 2.06f, 0.1f), wall);
        int number = 0;
        foreach (float z in new[] { -1.9f, -4.7f, -7.5f })
            foreach (int s in new[] { -1, 1 })
            {
                var door = Group(root, "Pintu Tetangga", new Vector3(s * (half + 0.01f), 0, z));
                door.localRotation = Quaternion.Euler(0, s * 90, 0);
                Part("pintu", "Pintu", door, new Vector3(-0.58f, 0.01f, -0.03f));
                Part("pintu", "Kusen", door);
                Box(door, "Pelat Nomor", new Vector3(0, 1.62f, -0.082f), new Vector3(0.16f, 0.075f, 0.008f), Custom("kuningan"));
                Sign(door, "Nomor", $"4{++number:00}", new Vector3(0, 1.62f, -0.0875f), 0.48f, new Color(0.12f, 0.09f, 0.06f), new Vector2(0.16f, 0.07f));
            }
        foreach (float z in new[] { -1.3f, -4.3f, -7.3f })
        {
            foreach (var part in new[] { "Kaca", "Rumah" }) Part("lampu", part, root, new Vector3(0, top, z)).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            PointLight(root, "Lampu Lorong", new Vector3(0, top - 0.22f, z), 6.5f, 1.8f, new Color(1f, 0.9f, 0.76f)).shadows = LightShadows.Soft;
        }
        var r = new RoomSketch(root);
        r.Real("potted_plant_04", 0.98f, 0, -0.45f, 0, 1.8f, false);
        float bangku = r.Real("painted_wooden_stool", -0.98f, 0, -3.3f, 90, 1f, false);
        r.Small("antique_ceramic_vase_01", -0.98f, bangku, -3.3f, 0, 0.7f);
        r.Real("korean_fire_extinguisher_01", 1.08f, 0, -3.25f, 270, 1f, false);
        r.Hang(() =>
        {
            r.Decor("hanging_picture_frame_02", -1.22f, 1.35f, -3.3f, 0.05f, 0.55f, 0.42f, 90);
            r.Decor("hanging_picture_frame_01", 1.22f, 1.35f, -6.1f, 0.05f, 0.5f, 0.4f, 270);
        });
        r.Settle();
        foreach (float z in new[] { -4.7f, -1.9f }) r.Flat("Keset", -0.88f, z, 0.42f, 0.7f, Floor7Art.Surface("KarpetAnak", "gingham_check", new Color(0.55f, 0.62f, 0.72f), 1.2f, true));
        var cabin = BuildCabin(root, new Vector3(0, 0, 0.93f), 180);
        var above = Sign(root, "Angka Luar", "4", new Vector3(0, 2.24f, -0.004f), 1.5f, new Color(1f, 0.56f, 0.16f), new Vector2(0.3f, 0.16f));
        Box(root, "Kotak Angka", new Vector3(0, 2.24f, 0.0f), new Vector3(0.3f, 0.17f, 0.006f), Mat("Gelap", 0x0E0C0B));
        above.transform.localPosition += Vector3.back * 0.002f;
        return cabin;
    }

    // ---------- Scene, kamera, dan layar ----------

    static ShotMark Mark(string name, Transform space, Vector3 from, Vector3 look, Vector3 to, Vector3 lookTo, float seconds, float fov, float focus = 0f, float sway = 0.35f, float bob = 0f)
    {
        Vector3 a = space.TransformPoint(from), b = space.TransformPoint(to);
        return new ShotMark
        {
            name = name, from = a, to = b, seconds = seconds, fov = fov, focus = focus, sway = sway, bob = bob,
            fromLook = Quaternion.LookRotation(space.TransformPoint(look) - a), toLook = Quaternion.LookRotation(space.TransformPoint(lookTo) - b)
        };
    }

    static VolumeProfile FilmLook() => Profile("Film", p =>
    {
        p.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
        var bloom = p.Add<Bloom>();
        bloom.threshold.Override(0.9f);
        bloom.intensity.Override(0.55f);
        bloom.scatter.Override(0.7f);
        var color = p.Add<ColorAdjustments>();
        color.postExposure.Override(1.15f);
        color.contrast.Override(6f);
        color.saturation.Override(-10f);
        var tone = p.Add<SplitToning>();
        tone.shadows.Override(new Color(0.44f, 0.49f, 0.55f));
        tone.highlights.Override(new Color(0.57f, 0.5f, 0.43f));
        var vignette = p.Add<Vignette>();
        vignette.intensity.Override(0.32f);
        vignette.smoothness.Override(0.5f);
        var grain = p.Add<FilmGrain>();
        grain.type.Override(FilmGrainLookup.Medium2);
        grain.intensity.Override(0.26f);
        grain.response.Override(0.75f);
    });

    static T NewStoryScene<T>(string name, Color ambient, string ambience, float volume, out Transform canvas) where T : CutsceneDirector
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, $"Assets/Scenes/{name}.unity");
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = ambient;
        RenderSettings.reflectionIntensity = 0.06f;
        RenderSettings.fog = false;

        var cam = new GameObject("Kamera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane = 0.03f;
        cam.farClipPlane = 60f;
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        data.antialiasingQuality = AntialiasingQuality.High;
        var look = new GameObject("Tampilan Film").AddComponent<Volume>();
        look.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>($"{LookDir}/Film.asset");

        var director = new GameObject("Sutradara").AddComponent<T>();
        director.view = cam;
        AudioSource Source(string label, bool loop, float v)
        {
            var a = Group(director.transform, label).gameObject.AddComponent<AudioSource>();
            a.playOnAwake = loop;
            a.loop = loop;
            a.volume = v;
            return a;
        }
        director.effects = Source("Efek", false, 1f);
        director.ambience = Source("Latar", true, volume);
        director.ambience.clip = Clip(ambience);
        director.screen = StoryScreen(out canvas);
        return director;
    }

    static CutsceneScreen StoryScreen(out Transform canvas)
    {
        var go = new GameObject("Layar", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        ScaleTo1080(go);
        canvas = go.transform;
        var screen = go.AddComponent<CutsceneScreen>();
        CanvasGroup Layer(string name)
        {
            var g = Rect(name, go.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<CanvasGroup>();
            g.blocksRaycasts = g.interactable = false;
            return g;
        }
        RectTransform Bar(string name, float edge)
        {
            var bar = Stretch(name, go.transform, null, Color.black).rectTransform;
            bar.anchorMin = new Vector2(0, edge);
            bar.anchorMax = new Vector2(1, edge);
            bar.pivot = new Vector2(0.5f, edge);
            bar.sizeDelta = new Vector2(0, 148);
            return bar;
        }
        screen.black = Layer("Hitam");
        Stretch("Isi", screen.black.transform, null, Color.black);
        screen.topBar = Bar("Bilah Atas", 1f);
        screen.bottomBar = Bar("Bilah Bawah", 0f);
        screen.words = Layer("Dialog");
        var bottom = new Vector2(0.5f, 0);
        Stretch("Alas", Rect("Tempat Alas", screen.words.transform, bottom, bottom, new Vector2(0, 74), new Vector2(1500, 170)), "bayangan", new Color(0, 0, 0, 0.6f));
        screen.speaker = Text("Nama", screen.words.transform, Sans, 26, new Color(0.86f, 0.32f, 0.26f), bottom, new Vector2(0, 114), new Vector2(900, 34), TextAlignmentOptions.Center, "", 8f);
        screen.speaker.fontStyle = FontStyles.UpperCase;
        screen.line = Text("Kalimat", screen.words.transform, SerifItalic, 46, Bone, bottom, new Vector2(0, 64), new Vector2(1400, 76), TextAlignmentOptions.Center);
        screen.center = Text("Tengah", go.transform, Sans, 230, new Color(1f, 0.52f, 0.14f), Vector2.one * 0.5f, Vector2.zero, new Vector2(900, 320), TextAlignmentOptions.Center);
        return screen;
    }

    static CutsceneSkip SetupSkip(CutsceneDirector director, float hold = 0f)
    {
        var root = new GameObject("Lewati Cutscene", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        ScaleTo1080(root);
        var corner = new Vector2(1, 0);
        KeyCap("Kotak", root.transform, "Spasi", corner, new Vector2(-146, 40), 84f);
        Text("Tulisan", root.transform, Sans, 27, Bone, corner, new Vector2(-56, 40), new Vector2(80, 38), TextAlignmentOptions.Right, "Lewati", 1f);
        if (hold > 0f) Text("Tahan", root.transform, Sans, 27, Bone, corner, new Vector2(-240, 40), new Vector2(90, 38), TextAlignmentOptions.Right, "Tahan", 1f);
        var skip = root.AddComponent<CutsceneSkip>();
        skip.hint = root.GetComponent<CanvasGroup>();
        skip.hold = hold;
        UnityEventTools.AddPersistentListener(skip.onSkip, director.Skip);
        return skip;
    }

    static void SaveStory(CutsceneDirector director)
    {
        EditorUtility.SetDirty(director);
        var scene = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static AudioSource Loop(Transform parent, string name, string clip, float volume, Vector3 at = default, bool around = false)
    {
        var a = Group(parent, name, at).gameObject.AddComponent<AudioSource>();
        a.clip = Clip(clip);
        a.loop = true;
        a.playOnAwake = false;
        a.volume = volume;
        if (!around) return a;
        a.spatialBlend = 1f;
        a.minDistance = 1.2f;
        a.maxDistance = 12f;
        a.rolloffMode = AudioRolloffMode.Linear;
        return a;
    }

    // ---------- Intro ----------

    static void IntroScene()
    {
        FilmLook();
        var d = NewStoryScene<IntroDirector>("IntroCutscene", new Color(0.47f, 0.39f, 0.36f), "KamarSenja.wav", 0.55f, out _);
        d.roomSet = new GameObject("Kamar");
        d.corridorSet = new GameObject("Lorong");
        d.corridorSet.transform.position = new Vector3(30, 0, 0);
        var room = BuildBedroom(d.roomSet.transform, false);
        d.mother = room.Mother;
        d.sun = room.Sun;
        d.shadowLamp = room.ShadowLamp;
        d.bounce = room.Bounce;
        d.floorLight = room.FloorLight;
        d.photo = room.Photo;
        d.photoFallen = room.Fallen;
        d.photoCrack = room.Crack;
        var door = Group(d.roomSet.transform, "Pintu Kamar", new Vector3(OpeningX, 0, -RoomZ - 0.06f));
        Part("pintu", "Pintu", door, new Vector3(-0.58f, 0.01f, 0));
        d.son = Shadow(d.roomSet.transform, "Bayangan Anak", "Son/lpMale_rig_tpose.fbx", "Son/Standing Arguing.fbx", new Vector3(-0.35f, 0, -1.15f), 270, 1.76f);
        d.motherShadow = Shadow(d.roomSet.transform, "Bayangan Ibu", "Mother/lpFemale_rig_tpose.fbx", "Mother/Standing Arguing (1).fbx", new Vector3(-1.5f, 0, -1.15f), 90, 1.6f);
        d.quarrel = Loop(d.transform, "Pertengkaran", "dialogBerantem.mp3", 0.8f);
        // Terdengar seperti dari balik dinding, jadi kata-katanya tidak jelas.
        d.quarrel.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 850f;
        d.footsteps = Loop(d.transform, "Langkah", "WalkingSound.mp3", 0.55f);

        d.cabin = BuildHall(d.corridorSet.transform);
        d.hand = Hand(d.corridorSet.transform);
        Transform cab = d.cabin.transform;
        d.handAway = Group(cab, "Tangan Menunggu", new Vector3(0.66f, 0.74f, 0.42f));
        d.handAway.localRotation = Quaternion.Euler(-32, 24, -40);
        d.handPress = Group(cab, "Tangan Menekan", new Vector3(0.70f, 1.083f, 0.768f));
        d.handPress.localRotation = Quaternion.Euler(-12, 30, -46);

        d.slap = Clip("SLAP.mp3");
        d.ringing = Clip("Denging.wav");
        d.glass = Clip("PecahKaca.wav");
        d.bell = Clip("ElevatorBell.mp3");
        d.doors = Clip("PintuLift.wav");
        d.button = Clip("TombolLift.wav");
        d.spark = Clip("Listrik.wav");

        Transform k = d.roomSet.transform, l = d.corridorSet.transform;
        var her = new Vector3(-1.1f, 1.08f, 1.2f);
        d.shots = new[]
        {
            Mark("kamar", k, new Vector3(0f, 1.58f, -2.15f), her + new Vector3(0.12f, 0.05f, 0), new Vector3(-0.55f, 1.44f, -0.75f), her, 13f, 42f),
            Mark("meja", k, new Vector3(1.18f, 1.24f, -0.12f), new Vector3(2.1f, 0.83f, 0.40f), new Vector3(1.12f, 1.12f, 0.52f), new Vector3(2.1f, 0.83f, 0.44f), 9f, 40f, 1.05f),
            Mark("dinding", k, new Vector3(-0.95f, 1.42f, 0.75f), new Vector3(-0.95f, 1.22f, -2.4f), new Vector3(-0.95f, 1.36f, 0.05f), new Vector3(-0.95f, 1.24f, -2.4f), 7f, 46f),
            Mark("lantai", k, new Vector3(1.05f, 0.62f, -0.78f), new Vector3(1.58f, 0.14f, -0.06f), new Vector3(1.20f, 0.45f, -0.55f), new Vector3(1.53f, 0.02f, -0.11f), 6f, 42f, 0.72f),
            Mark("lorong", l, new Vector3(0, 1.6f, -7.2f), new Vector3(0, 1.35f, 0), new Vector3(0, 1.6f, -1.25f), new Vector3(0, 1.4f, 1f), 7.2f, 60f, 0f, 0.5f, 0.028f),
            Mark("tombol", cab, new Vector3(0.26f, 1.52f, 0.12f), new Vector3(0.70f, 1.17f, 0.8f), new Vector3(0.30f, 1.50f, 0.18f), new Vector3(0.70f, 1.17f, 0.8f), 3f, 50f),
            Mark("lift", cab, new Vector3(-0.12f, 1.60f, -0.58f), new Vector3(0.05f, 1.50f, 0.8f), new Vector3(-0.12f, 1.60f, -0.62f), new Vector3(0.05f, 1.56f, 0.8f), 5f, 64f),
            Mark("angka", cab, new Vector3(-0.10f, 1.56f, -0.10f), new Vector3(0, 2.13f, 0.75f), new Vector3(-0.06f, 1.62f, 0.10f), new Vector3(0, 2.15f, 0.75f), 8f, 38f, 0f, 0.6f),
        };
        d.nextScene = "MainScene";
        SetupSkip(d);
        SaveStory(d);
    }

    static Transform Hand(Transform parent)
    {
        var root = Group(parent, "Tangan");
        var body = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/HP/tangan_tunjuk.fbx"), root);
        foreach (var r in body.GetComponentsInChildren<Renderer>())
            r.sharedMaterial = r.name.StartsWith("Lengan") ? Textured("HP Lengan", "lengan", 0.1f) : Textured("HP Tangan", "tangan", 0.35f);
        return root;
    }

    /// <summary>Tokoh lama yang hanya menghasilkan bayangan.</summary>
    static ShadowActor Shadow(Transform parent, string name, string model, string motion, Vector3 at, float yaw, float height)
    {
        var root = Group(parent, name, at);
        root.localRotation = Quaternion.Euler(0, yaw, 0);
        var body = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/3D Models/" + model), root);
        body.transform.localScale *= height / RenderBounds(body).size.y;
        foreach (var r in body.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        var clip = AssetDatabase.LoadAllAssetsAtPath("Assets/3D Models/" + motion).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
        string path = $"{LookDir}/{name}.controller";
        AssetDatabase.DeleteAsset(path);
        var animator = body.GetComponent<Animator>();
        animator.runtimeAnimatorController = AnimatorController.CreateAnimatorControllerAtPathWithClip(path, clip);
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        return body.AddComponent<ShadowActor>();
    }

    // ---------- Di antara putaran ----------

    static void InterludeScene()
    {
        var d = NewStoryScene<InterludeDirector>("OutroCutscene", new Color(0.12f, 0.115f, 0.11f), "Latar1.wav", 0.35f, out _);
        // Digeser dari titik nol supaya pola batunya tidak kembar di kedua dinding.
        d.cabin = BuildCabin(null, new Vector3(13.37f, 0, 5.21f), 0);
        // Di luar pintu hanya ada gelap.
        d.crying = Loop(d.transform, "Tangis", "Isak.wav", 0.8f);
        d.bell = Clip("ElevatorBell.mp3");
        d.doors = Clip("PintuLift.wav");
        d.spark = Clip("Listrik.wav");
        d.scare = Clip("Ketahuan.wav");

        var main = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Additive);
        var angel = main.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AngelAI>(true)).First();
        // Seluruh badannya disalin bersama tulangnya; hanya pose menangis yang dipakai.
        var body = Object.Instantiate(angel.visual);
        body.GantiPose("idle");
        var source = angel.visual.transform;
        var figure = new GameObject("Sosok Menangis");
        body.transform.SetParent(figure.transform, false);
        body.transform.localPosition = Vector3.Scale(source.localPosition, source.parent.lossyScale);
        body.transform.localRotation = source.localRotation;
        body.transform.localScale = source.lossyScale;
        foreach (var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>()) skin.updateWhenOffscreen = true;
        Object.DestroyImmediate(body);
        EditorSceneManager.CloseScene(main, true);
        figure.transform.localScale = Vector3.one * 0.84f;
        d.figure = figure.transform;
        d.figureSteps = new[] { (new Vector3(-0.42f, 0, -0.42f), 225f), (new Vector3(-0.30f, 0, -0.24f), 110f), (new Vector3(0.02f, 0, 0.08f), 45f) }.Select((p, i) =>
        {
            var step = Group(d.cabin.transform, $"Sosok {i + 1}", p.Item1);
            step.localRotation = Quaternion.Euler(0, p.Item2, 0);
            return step;
        }).ToArray();

        Transform cab = d.cabin.transform;
        d.shots = new[]
        {
            Mark("pintu", cab, new Vector3(-0.12f, 1.60f, -0.58f), new Vector3(0.05f, 1.50f, 0.8f), new Vector3(-0.10f, 1.60f, -0.62f), new Vector3(0.05f, 1.6f, 0.8f), 4f, 64f),
            Mark("angka", cab, new Vector3(-0.12f, 1.54f, -0.18f), new Vector3(0, 2.13f, 0.75f), new Vector3(-0.05f, 1.62f, 0.06f), new Vector3(0, 2.15f, 0.75f), 14f, 40f, 0f, 0.6f),
            Mark("sudut", cab, new Vector3(0.52f, 1.56f, 0.58f), new Vector3(-0.42f, 1.22f, -0.5f), new Vector3(0.54f, 1.55f, 0.60f), new Vector3(-0.30f, 1.36f, -0.4f), 16f, 62f, 0f, 0.7f),
        };
        d.nextScene = "MainScene";
        SetupSkip(d);
        SaveStory(d);
    }

    // ---------- Ending ----------

    static void EndingScene()
    {
        var d = NewStoryScene<EndingDirector>("EndingScene", new Color(0.23f, 0.275f, 0.38f), "KamarMalam.wav", 0.5f, out var canvas);
        var room = new GameObject("Kamar Malam").transform;
        var set = BuildBedroom(room, true);
        d.mother = set.Mother;
        d.mother.weeping = 1f;
        // Tidak ada yang dibereskan sejak ia pergi.
        set.Photo.SetPositionAndRotation(set.Fallen.position, set.Fallen.rotation);
        d.cabin = BuildCabin(null, new Vector3(OpeningX, 0, -RoomZ - 0.12f - 0.83f), 0);
        Solidify(d.cabin);
        // Cahaya lift sampai ke punggung Ibu selama pintunya terbuka.
        d.cabin.lamp.range = 10f;
        d.cabin.lamp.intensity = 3.4f;
        d.crying = Loop(set.Mother.transform, "Tangis", "Isak.wav", 0.9f, new Vector3(0, 0.6f, 0), true);
        d.bell = Clip("ElevatorBell.mp3");
        d.doors = Clip("PintuLift.wav");
        d.breath = Clip("Napas.wav");

        Transform cab = d.cabin.transform;
        var start = cab.TransformPoint(new Vector3(0, 0, -0.3f));
        var player = new GameObject("Pemain", typeof(CharacterController), typeof(EndingWalker)) { tag = "Player" };
        player.transform.position = start;
        var body = player.GetComponent<CharacterController>();
        body.radius = 0.24f;
        body.height = 1.7f;
        body.center = new Vector3(0, 0.87f, 0);
        body.stepOffset = 0.15f;
        d.walker = player.GetComponent<EndingWalker>();
        d.walker.view = Group(player.transform, "Mata", new Vector3(0, 1.58f, 0));
        d.walker.footsteps = Loop(player.transform, "Langkah", "WalkingSound.mp3", 0.35f);
        d.walker.footsteps.pitch = 0.62f;

        d.shots = new[] { Mark("lift", cab, new Vector3(0, 1.58f, -0.3f), new Vector3(0, 1.72f, 0.8f), new Vector3(0, 1.58f, -0.3f), new Vector3(0, 1.58f, 0.8f), 6f, 60f, 0f, 0.25f) };
        d.skip = SetupSkip(d, 1.2f);
        d.result = ResultPages(canvas);
        new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));
        SaveStory(d);
    }

    static ResultView ResultPages(Transform canvas)
    {
        var middle = Vector2.one * 0.5f;
        var view = canvas.gameObject.AddComponent<ResultView>();
        var page = Rect("Hasil", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        view.results = page.gameObject.AddComponent<CanvasGroup>();
        Text("Judul", page, Serif, 92, Bone, middle, new Vector2(0, 306), new Vector2(1300, 120), TextAlignmentOptions.Center, "Kau kembali ke lantai 7");
        Picture("Garis", page, null, Blood, middle, new Vector2(0, 232), new Vector2(96, 3));
        var names = new List<TMP_Text>();
        var values = new List<TMP_Text>();
        for (int i = 0; i < 4; i++)
        {
            float y = 130 - i * 66;
            names.Add(Text($"Nama {i}", page, Sans, 32, new Color(0.56f, 0.54f, 0.5f), middle, new Vector2(-190, y), new Vector2(340, 50), TextAlignmentOptions.Right, "", 5f));
            values.Add(Text($"Nilai {i}", page, Sans, 40, Bone, middle, new Vector2(210, y), new Vector2(380, 50), TextAlignmentOptions.Left, "", 1f));
        }
        view.names = names.ToArray();
        view.values = values.ToArray();
        view.recordText = Text("Rekor", page, Sans, 34, new Color(1f, 0.78f, 0.36f), middle, new Vector2(0, -152), new Vector2(900, 50), TextAlignmentOptions.Center, "", 5f);
        view.missingText = Text("Catatan", page, SerifItalic, 38, new Color(0.7f, 0.67f, 0.62f), middle, new Vector2(0, -214), new Vector2(1100, 56), TextAlignmentOptions.Center);
        var next = TextButton("NextButton", page, "LANJUT", middle, new Vector2(-70, -336), view.OpenCredits, 44f);
        view.nextButton = next.gameObject.AddComponent<CanvasGroup>();

        var roll = Rect("Kredit", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        view.credits = roll.gameObject.AddComponent<CanvasGroup>();
        var text = Text("Daftar", roll, Serif, 42, Bone, new Vector2(0.5f, 0), Vector2.zero, new Vector2(1200, 100), TextAlignmentOptions.Top, Credits());
        text.lineSpacing = 6f;
        text.rectTransform.pivot = new Vector2(0.5f, 1f);
        text.rectTransform.anchoredPosition = Vector2.zero;
        view.creditText = text;
        view.creditRoll = text.rectTransform;
        TextButton("MenuButton", roll, "MENU UTAMA", new Vector2(0, 0), new Vector2(72, 62), view.ToMenu, 30f);
        view.music = Loop(canvas, "Musik Kredit", "MainMenuBacksound.mp3", 0.55f);
        EditorUtility.SetDirty(view);
        return view;
    }

    /// <summary>Nama tim dibaca dari Assets/Resources/Floor7/Tim.txt; selama masih kosong, bagiannya tidak tampil.</summary>
    static string Credits()
    {
        var team = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/Floor7/Tim.txt");
        var lines = new List<string> { "<size=104>The 7th Floor</size>", "<color=#D83D30><cspace=0.4em>KARMA</cspace></color>", "", "" };
        void Part(string title, params string[] content)
        {
            lines.Add($"<size=25><color=#8C877C><cspace=0.18em>{title}</cspace></color></size>");
            lines.AddRange(content);
            lines.Add("");
        }
        var members = team == null ? new string[0] : team.text.Split('\n').Select(x => x.Trim()).Where(x => x != "" && !x.StartsWith("#")).ToArray();
        if (members.Length > 0) Part("DIBUAT OLEH", members);
        Part("DIBUAT DENGAN", "Unity 6", "Blender 5");
        Part("MODEL DAN TEKSTUR", "Poly Haven", "Human Base Meshes, Blender Studio", "Weeping Angel");
        Part("HURUF", "Cormorant Garamond", "Barlow Condensed", "Nothing You Could Do");
        lines.AddRange(new[] { "", "", "<size=44><i>Untuk setiap Ibu yang menunggu di depan lift.</i></size>", "", "" });
        return string.Join("\n", lines);
    }
}
