using System;
using System.IO;
using SeventhFloor;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

/// <summary>Membuat prefab sederhana Lantai 7. Aman dijalankan ulang.</summary>
public static partial class Floor7Setup
{
    const string PrefabDir = "Assets/Prefabs/Floor7";
    const string MaterialDir = "Assets/Materials/Floor7";
    const float WallHeight = 3f, WallThickness = 0.2f, DoorWidth = 1.2f, DoorHeight = 2.2f;
    const float Cell = FloorLayout.CellSize;
    const float WallLength = Cell - WallThickness;

    static Material WallMat => Floor7Art.Surface("Dinding", "decrepit_wallpaper", new Color(0.72f, 0.72f, 0.66f), 2.4f, true, "castle_wall_slates");
    static Material Skirting => Floor7Art.Surface("LisDinding", "wood_cabinet_worn_long", new Color(0.42f, 0.38f, 0.36f), 1.2f, true, "castle_wall_slates");
    static Material CabinMetal => Floor7Art.Surface("DindingLift", "metal_plate_02", new Color(0.55f, 0.58f, 0.6f), 1.5f, true, "castle_wall_slates");
    static Material Wood => Custom("kayu");
    static Material DarkWood => Custom("kayu_gelap");
    static Material Metal => Custom("logam");
    static Material Fabric => Custom("seprai");

    /// <summary>Material untuk benda ber-UV meter, menurut nama slot di Tools/Blender/buat_model.py.</summary>
    static Material Custom(string slot)
    {
        Material M(string surface, int rgb, float meter, float rough = 1f) =>
            Floor7Art.Surface("Benda/" + slot, surface, new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255), meter, false, null, rough);
        switch (slot.Split('.')[0])
        {
            case "kayu": return M("wood_cabinet_worn_long", 0xB0A296, 1.1f);
            case "kayu_gelap": return M("wood_cabinet_worn_long", 0x6A5C54, 1.1f);
            case "logam": return M("metal_plate_02", 0xA8ACB0, 1f, 0.8f);
            case "kuningan": return M("metal_plate_02", 0xC79A4E, 0.6f, 0.7f);
            case "loker": return M("green_metal_rust", 0xA9BDB6, 1.2f);
            case "cat": return M("plastered_wall_04", 0xE4E0D4, 1f, 0.45f);
            case "porselen": return M("plastered_wall_04", 0xF4F2EC, 1.5f, 0.2f);
            case "seprai": return M("rough_linen", 0xCFC8BA, 0.5f);
            case "selimut": return M("gingham_check", 0x7F93B8, 0.6f);
            case "batu": return M("rough_plasterbrick_05", 0x9A9C9E, 0.8f);
            case "buku_a": return M("rough_linen", 0x6E2F2A, 0.4f);
            case "buku_b": return M("rough_linen", 0x2F4A3C, 0.4f);
            case "buku_c": return M("rough_linen", 0x8A7748, 0.4f);
            case "lampu": return Mat("LampuNyala", 0xFFE2B0, 0, 0.2f, 1.5f);
            default: return Mat("Gelap", 0x0E0C0B);
        }
    }

    static GameObject Part(string file, string part, Transform parent, Vector3 position = default, float yaw = 0f)
    {
        var go = Floor7Art.Custom(file, part, parent, Custom);
        go.transform.localPosition = position;
        go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        return go;
    }

    /// <summary>Kotak yang hanya menjadi collider, karena tampilannya dari model.</summary>
    static GameObject Hidden(GameObject box)
    {
        UnityEngine.Object.DestroyImmediate(box.GetComponent<Renderer>());
        UnityEngine.Object.DestroyImmediate(box.GetComponent<MeshFilter>());
        return box;
    }

    static void Trim(Transform root, float x, float length)
    {
        foreach (var side in new[] { -1, 1 })
        {
            var low = Box(root, "Lis Bawah", new Vector3(x, 0.075f, side * (WallThickness / 2 + 0.01f)), new Vector3(length, 0.15f, 0.02f), Skirting);
            var high = Box(root, "Lis Atas", new Vector3(x, WallHeight - 0.05f, side * (WallThickness / 2 + 0.015f)), new Vector3(length, 0.1f, 0.03f), Skirting);
            UnityEngine.Object.DestroyImmediate(low.GetComponent<Collider>());
            UnityEngine.Object.DestroyImmediate(high.GetComponent<Collider>());
        }
    }

    [MenuItem("Floor7/1. Buat Prefab")]
    public static void CreatePrefabs()
    {
        Directory.CreateDirectory(PrefabDir);
        Directory.CreateDirectory(MaterialDir);
        AssetDatabase.Refresh();
        EnsureMapLayer();

        var wall = SavePart("Dinding", root =>
        {
            Box(root, "Dinding", new Vector3(0, WallHeight / 2, 0), new Vector3(WallLength, WallHeight, WallThickness), WallMat);
            Trim(root, 0, WallLength);
        });
        var post = SavePart("Tiang", root =>
            Box(root, "Tiang", new Vector3(0, WallHeight / 2, 0), new Vector3(WallThickness, WallHeight, WallThickness), WallMat));
        var floor = SavePart("Lantai", root =>
            Box(root, "Lantai", new Vector3(0, -0.05f, 0), new Vector3(Cell, 0.1f, Cell), Floor7Art.Surface("LantaiLorong", "floor_tiles_06", new Color(0.62f, 0.58f, 0.54f), 2.6f, true, "cobblestone_floor_08")));
        var ceiling = SavePart("Plafon", BuildCeiling);
        var lamp = SavePart("Lampu", BuildLamp);
        var doorway = SavePart("Pintu", BuildDoorway);
        var lift = SavePart("Lift", BuildLift);
        var key = SavePart("Kunci", BuildKey);
        var coin = SavePart("Koin", BuildCoin);
        var battery = SavePart("Baterai", BuildBattery);
        SavePart("Koin Lempar", BuildThrownCoin);
        var locker = SavePart("Loker", root => BuildLocker(root, "loker"));
        var wardrobe = SavePart("Lemari Sembunyi", root => BuildLocker(root, "lemari"));
        var rooms = CreateRooms(locker, wardrobe);

        var mapCell = SavePart("Peta Sel", root =>
            MapPiece(root, -2f, new Vector2(Cell, Cell), Unlit("PetaLorong", 0x2C3A44)));
        var mapWall = SavePart("Peta Dinding", root =>
            MapPiece(root, -1.9f, new Vector2(Cell + 0.3f, 0.3f), Unlit("PetaDinding", 0xB8C8D0)));

        SavePart("Lantai7", root =>
        {
            var surface = root.gameObject.AddComponent<NavMeshSurface>();
            surface.overrideVoxelSize = true;
            surface.voxelSize = 0.1f;
            root.gameObject.AddComponent<LightDistanceCuller>();
            var b = root.gameObject.AddComponent<FloorBuilder>();
            root.gameObject.AddComponent<LampEffects>();
            var blackout = root.gameObject.AddComponent<BlackoutDirector>();
            blackout.audioSource = root.gameObject.AddComponent<AudioSource>();
            blackout.audioSource.playOnAwake = false;
            blackout.warningClip = Clip("Listrik.wav");
            b.mapCellPrefab = mapCell; b.mapWallPrefab = mapWall;
            b.mapRoomMaterial = Unlit("PetaRuangan", 0x4E6A7A);
            b.mapLobbyMaterial = Unlit("PetaLobi", 0x7A3A3A);
            b.mapDoorMaterial = Unlit("PetaPintu", 0xD8A040);
            b.wallPrefab = wall; b.postPrefab = post; b.floorPrefab = floor; b.ceilingPrefab = ceiling;
            b.lampPrefab = lamp; b.doorwayPrefab = doorway; b.liftPrefab = lift;
            b.keyPrefab = key; b.coinPrefab = coin; b.batteryPrefab = battery; b.lockerPrefab = locker; b.roomPrefabs = rooms;
        });
        AssetDatabase.SaveAssets();
        Debug.Log("Floor7: prefab selesai dibuat.");
    }

    public const string MapLayer = "Peta";

    /// <summary>Peta HP punya layer sendiri supaya letak kunci tidak ikut terlihat.</summary>
    static void EnsureMapLayer()
    {
        if (LayerMask.NameToLayer(MapLayer) >= 0) return;
        var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tags.FindProperty("layers");
        for (int i = 7; i < layers.arraySize; i++)
        {
            var slot = layers.GetArrayElementAtIndex(i);
            if (!string.IsNullOrEmpty(slot.stringValue)) continue;
            slot.stringValue = MapLayer;
            tags.ApplyModifiedPropertiesWithoutUndo();
            return;
        }
    }

    static Material Unlit(string name, int rgb)
    {
        var mat = Mat(name, rgb);
        mat.shader = Shader.Find("Universal Render Pipeline/Unlit");
        return mat;
    }

    static void MapPiece(Transform root, float y, Vector2 size, Material material)
    {
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Peta";
        quad.layer = LayerMask.NameToLayer(MapLayer);
        quad.transform.SetParent(root, false);
        quad.transform.localPosition = new Vector3(0, y, 0);
        quad.transform.localRotation = Quaternion.Euler(90, 0, 0);
        quad.transform.localScale = new Vector3(size.x, size.y, 1);
        UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
        var r = quad.GetComponent<Renderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    static GameObject SavePart(string name, Action<Transform> build)
    {
        var root = new GameObject(name);
        try
        {
            build(root.transform);
            return PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/{name}.prefab");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    static Material Mat(string name, int rgb, float metallic = 0f, float smoothness = 0.15f, float emission = 0f)
    {
        string path = $"{MaterialDir}/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        Color color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        if (emission > 0f)
        {
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            mat.SetColor("_EmissionColor", color * emission);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = material;
        return go;
    }

    static Transform Group(Transform parent, string name, Vector3 position = default)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = position;
        return t;
    }

    static void IgnoreNavMesh(GameObject go) => go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;

    static void BuildCeiling(Transform root)
    {
        // Quad hanya terlihat dari bawah, jadi kamera peta di atas tetap bisa melihat ke dalam.
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Plafon";
        quad.transform.SetParent(root, false);
        quad.transform.localPosition = new Vector3(0, WallHeight, 0);
        quad.transform.localRotation = Quaternion.Euler(-90, 0, 0);
        quad.transform.localScale = new Vector3(Cell, Cell, 1);
        UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.GetComponent<Renderer>().sharedMaterial = Floor7Art.Surface("Plafon", "plastered_wall_04", new Color(0.72f, 0.70f, 0.66f), 3f, true, "castle_wall_slates");
    }

    static void BuildLamp(Transform root)
    {
        // Kaca harus menjadi renderer pertama: LampEffects mengatur nyalanya.
        foreach (var part in new[] { "Kaca", "Rumah" })
            Part("lampu", part, root, new Vector3(0, WallHeight, 0)).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var light = Group(root, "Cahaya", new Vector3(0, WallHeight - 0.15f, 0)).gameObject.AddComponent<Light>();
        light.transform.localRotation = Quaternion.Euler(90, 0, 0);
        // Lampu sorot ke bawah: bayangannya jauh lebih murah daripada lampu titik dan tidak menembus dinding.
        light.type = LightType.Spot;
        light.spotAngle = 155f;
        light.innerSpotAngle = 90f;
        light.range = 7f;
        light.intensity = 9f;
        light.color = new Color(1f, 0.82f, 0.6f);
        light.shadows = LightShadows.Hard;
    }

    static void DoorFrame(Transform root, float width, float height)
    {
        float side = (WallLength - width) / 2;
        float x = width / 2 + side / 2;
        Box(root, "Sisi Kiri", new Vector3(-x, WallHeight / 2, 0), new Vector3(side, WallHeight, WallThickness), WallMat);
        Box(root, "Sisi Kanan", new Vector3(x, WallHeight / 2, 0), new Vector3(side, WallHeight, WallThickness), WallMat);
        Box(root, "Atas", new Vector3(0, (WallHeight + height) / 2, 0), new Vector3(width, WallHeight - height, WallThickness), WallMat);
        // Lis berhenti di tepi kusen.
        const float frame = 0.11f;
        Trim(root, -x - frame / 2, side - frame);
        Trim(root, x + frame / 2, side - frame);
    }

    static void BuildDoorway(Transform root)
    {
        DoorFrame(root, DoorWidth, DoorHeight);
        var hinge = Group(root, "Engsel", new Vector3(-DoorWidth / 2, 0, 0));
        IgnoreNavMesh(hinge.gameObject);
        var leaf = Hidden(Box(hinge, "Daun Pintu", new Vector3(DoorWidth / 2, DoorHeight / 2, 0),
            new Vector3(DoorWidth - 0.04f, DoorHeight - 0.04f, 0.06f), Wood));
        Part("pintu", "Pintu", hinge, new Vector3(0.02f, 0.01f, 0));
        Part("pintu", "Kusen", root);
        var door = root.gameObject.AddComponent<Door>();
        door.hinge = hinge;
        door.leafColliders = new[] { leaf.GetComponent<Collider>() };
        door.audioSource = Speaker(root, 12f);
        door.rattleClip = Clip("Gagang.wav");
        door.openClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/Door Opening Sound Effect.mp3");
    }

    static void BuildLocker(Transform root, string model)
    {
        const float w = 0.75f, h = 2f, d = 0.65f, t = 0.03f;
        var mod = root.gameObject.AddComponent<NavMeshModifier>();
        mod.overrideArea = true;
        mod.area = 1;
        var material = Metal;
        Hidden(Box(root, "Belakang", new Vector3(0, h / 2, -d / 2 + t / 2), new Vector3(w, h, t), material));
        Hidden(Box(root, "Kiri", new Vector3(-w / 2 + t / 2, h / 2, 0), new Vector3(t, h, d), material));
        Hidden(Box(root, "Kanan", new Vector3(w / 2 - t / 2, h / 2, 0), new Vector3(t, h, d), material));
        Hidden(Box(root, "Atas", new Vector3(0, h - t / 2, 0), new Vector3(w, t, d), material));
        Hidden(Box(root, "Alas", new Vector3(0, t / 2, 0), new Vector3(w, t, d), material));
        Part(model, "Badan", root);

        // Pintu dengan celah sungguhan setinggi mata, jadi pemain benar-benar mengintip lewat sana.
        var hinge = Group(root, "Engsel", new Vector3(-w / 2, 0, d / 2));
        Part(model, "Pintu", hinge);
        var leaf = hinge.gameObject.AddComponent<BoxCollider>();
        leaf.center = new Vector3(w / 2, h / 2, 0);
        leaf.size = new Vector3(w, h, t);

        var scratches = Group(hinge, "Goresan");
        var mark = Mat("Goresan", 0x0A0808);
        for (int i = 0; i < 4; i++)
        {
            var s = Box(scratches, "Gores", new Vector3(0.22f + i * 0.1f, 1.05f + i * 0.05f, 0.028f), new Vector3(0.012f, 0.55f, 0.01f), mark);
            s.transform.localRotation = Quaternion.Euler(0, 0, 14f);
            UnityEngine.Object.DestroyImmediate(s.GetComponent<Collider>());
        }

        var locker = root.gameObject.AddComponent<Locker>();
        locker.hinge = hinge;
        locker.eye = Group(root, "Mata", new Vector3(0, 1.55f, 0.1f));
        locker.exit = Group(root, "Titik Keluar", new Vector3(0, 0, 0.95f));
        locker.scratches = scratches.gameObject;
        locker.audioSource = Speaker(root, 14f);
        locker.doorClip = Clip("Loker.wav");
        locker.breakClip = Clip("LokerRusak.wav");
    }

    static void BuildLift(Transform root)
    {
        // Sumbu Z mengarah keluar peta, jadi kabin berada di luar dinding lobi.
        const float width = 1.6f, depth = 2f, middle = depth / 2 + 0.1f;
        DoorFrame(root, width, DoorHeight);
        Box(root, "Lantai Kabin", new Vector3(0, -0.05f, middle), new Vector3(width + 0.4f, 0.1f, depth), CabinMetal);
        Box(root, "Belakang", new Vector3(0, WallHeight / 2, depth + 0.15f), new Vector3(width + 0.4f, WallHeight, 0.1f), CabinMetal);
        Box(root, "Samping Kiri", new Vector3(-width / 2 - 0.15f, WallHeight / 2, middle), new Vector3(0.1f, WallHeight, depth), CabinMetal);
        Box(root, "Samping Kanan", new Vector3(width / 2 + 0.15f, WallHeight / 2, middle), new Vector3(0.1f, WallHeight, depth), CabinMetal);
        Box(root, "Langit Kabin", new Vector3(0, DoorHeight + 0.15f, middle), new Vector3(width + 0.4f, 0.1f, depth), CabinMetal);
        var left = Box(root, "Pintu Kiri", new Vector3(-width / 4, DoorHeight / 2, 0), new Vector3(width / 2 - 0.01f, DoorHeight, 0.08f), Metal);
        var right = Box(root, "Pintu Kanan", new Vector3(width / 4, DoorHeight / 2, 0), new Vector3(width / 2 - 0.01f, DoorHeight, 0.08f), Metal);
        foreach (var leaf in new[] { left, right })
        {
            Hidden(leaf);
            // Skala kotaknya dibalik supaya model daun tetap berukuran asli.
            var skin = Part("daun_lift", null, leaf.transform, new Vector3(0, -0.5f, 0));
            skin.transform.localScale = new Vector3(1f / leaf.transform.localScale.x, 1f / leaf.transform.localScale.y, 1f / leaf.transform.localScale.z);
        }
        IgnoreNavMesh(left);
        IgnoreNavMesh(right);

        var area = Group(root, "Area Tombol", new Vector3(0, DoorHeight / 2, 0)).gameObject;
        IgnoreNavMesh(area);
        var trigger = area.AddComponent<BoxCollider>();
        trigger.size = new Vector3(width, DoorHeight, 0.3f);
        trigger.isTrigger = true;

        var locked = Mat("LampuTerkunci", 0xD02010, 0, 0.3f, 3f);
        var lift = root.gameObject.AddComponent<LiftExit>();
        lift.leftDoor = left.transform;
        lift.rightDoor = right.transform;
        lift.lockedMaterial = locked;
        lift.unlockedMaterial = Mat("LampuTerbuka", 0x20C040, 0, 0.3f, 3f);
        lift.lockLamps = new Renderer[3];
        for (int i = 0; i < 3; i++)
        {
            var bulb = Box(root, $"Lampu Kunci {i + 1}", new Vector3((i - 1) * 0.3f, DoorHeight + 0.25f, -0.12f), new Vector3(0.14f, 0.14f, 0.06f), locked);
            UnityEngine.Object.DestroyImmediate(bulb.GetComponent<Collider>());
            lift.lockLamps[i] = bulb.GetComponent<Renderer>();
        }
        lift.cabinLight = Group(root, "Cahaya Kabin", new Vector3(0, 1.9f, 0.9f)).gameObject.AddComponent<Light>();
        lift.cabinLight.type = LightType.Point;
        lift.cabinLight.range = 9f;
        lift.cabinLight.intensity = 5f;
        lift.cabinLight.color = new Color(0.8f, 1f, 0.9f);
        lift.cabinLight.shadows = LightShadows.Hard;
        lift.cabinLight.enabled = false;
    }

    static AudioSource Speaker(Transform root, float maxDistance)
    {
        var a = root.gameObject.AddComponent<AudioSource>();
        a.playOnAwake = false;
        a.spatialBlend = 1f;
        a.rolloffMode = AudioRolloffMode.Linear;
        a.minDistance = 1f;
        a.maxDistance = maxDistance;
        return a;
    }

    /// <summary>Memasang model yang sudah ada, dengan ukuran dan titik tengah yang pasti.</summary>
    static void Visual(Transform parent, string modelPath, float targetSize)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath), parent);
        go.name = "Model";
        foreach (var c in go.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(c);
        var b = RenderBounds(go);
        go.transform.localScale *= targetSize / Mathf.Max(b.size.x, b.size.y, b.size.z);
        go.transform.position += parent.position - RenderBounds(go).center;
    }

    static Bounds RenderBounds(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        var b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    static void BuildKey(Transform root)
    {
        Visual(root, "Assets/3D Models/ExitKey/ExitKey.fbx", 0.35f);
        var box = root.gameObject.AddComponent<BoxCollider>();
        box.size = Vector3.one * 0.45f;
        box.isTrigger = true;
        root.gameObject.AddComponent<KeyItem>().model = root.GetChild(0);
        // Kilau kecil supaya kunci bisa ditemukan di ruangan gelap.
        var glow = Group(root, "Kilau", Vector3.up * 0.2f).gameObject.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.range = 1.3f;
        glow.intensity = 0.25f;
        glow.color = new Color(1f, 0.8f, 0.35f);
    }

    static void BuildBattery(Transform root)
    {
        var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        body.name = "Badan";
        body.transform.SetParent(root, false);
        body.transform.localScale = new Vector3(0.09f, 0.08f, 0.09f);
        body.GetComponent<Renderer>().sharedMaterial = Mat("Baterai", 0x2F8F4A, 0.2f, 0.5f, 0.35f);
        UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());
        var tip = Box(root, "Kutub", new Vector3(0, 0.09f, 0), new Vector3(0.035f, 0.025f, 0.035f), Metal);
        UnityEngine.Object.DestroyImmediate(tip.GetComponent<Collider>());
        var box = root.gameObject.AddComponent<BoxCollider>();
        box.size = Vector3.one * 0.35f;
        box.isTrigger = true;
        root.gameObject.AddComponent<BatteryItem>().pickupClip = Clip("Baterai.wav");
    }

    static void BuildThrownCoin(Transform root)
    {
        Visual(root, "Assets/3D Models/Coins/lp.fbx", 0.12f);
        var ball = root.gameObject.AddComponent<SphereCollider>();
        ball.radius = 0.06f;
        var rb = root.gameObject.AddComponent<Rigidbody>();
        rb.mass = 0.1f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        var coin = root.gameObject.AddComponent<ThrownCoin>();
        coin.source = Speaker(root, 25f);
        coin.landClip = Clip("Koin.wav");
    }

    static void BuildCoin(Transform root)
    {
        Visual(Group(root, "Putar", new Vector3(0, 0.9f, 0)), "Assets/3D Models/Coins/lp.fbx", 0.3f);
        var ball = root.gameObject.AddComponent<SphereCollider>();
        ball.center = new Vector3(0, 0.9f, 0);
        ball.radius = 0.6f;
        ball.isTrigger = true;
        root.gameObject.AddComponent<CoinItem>().model = root.GetChild(0);
    }
}
