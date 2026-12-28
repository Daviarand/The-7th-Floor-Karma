using System;
using System.IO;
using System.Linq;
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
    static Material CabinMetal => Floor7Art.Surface("DindingLift", "baja_sikat", new Color(0.86f, 0.87f, 0.88f), 1.1f, true, "castle_wall_slates");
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
            case "kardus": return M("plastered_wall_04", 0xA9814F, 0.9f, 1f);
            case "lakban": return M("plastered_wall_04", 0xC9B48A, 1f, 0.5f);
            case "cermin": return Mat("Cermin", 0x9FB0B4, 0.55f, 0.94f);
            case "porselen": return M("plastered_wall_04", 0xF4F2EC, 1.5f, 0.2f);
            case "seprai": return M("rough_linen", 0xCFC8BA, 0.5f);
            case "selimut": return M("gingham_check", 0x7F93B8, 0.6f);
            case "batu": return M("rough_plasterbrick_05", 0x9A9C9E, 0.8f);
            case "lift": return CabinMetal;
            case "lantai_lift": return Floor7Art.Surface("LantaiLift", "concrete_floor_worn_001", new Color(0.32f, 0.31f, 0.30f), 1.2f, true, "cobblestone_floor_08");
            case "tombol": return Mat("TombolLift", 0xB9B3A6, 0, 0.45f);
            case "tirai": return M("rough_linen", 0xC4AE8C, 0.5f);
            case "rotan": return M("rough_linen", 0xC79A55, 0.07f);
            case "rotan_tua": return M("rough_linen", 0x8A5A2C, 0.05f);
            case "nasi": return M("plastered_wall_04", 0xFFFBF0, 0.05f);
            case "kaca": return Floor7Art.Glass($"{Floor7Art.MaterialDir}/Kaca.mat");
            case "air": return Floor7Art.Glass($"{Floor7Art.MaterialDir}/Kaca.mat");
            case "amber": return Mat("Amber", 0x6E2E0C, 0, 0.88f);
            case "buku_a": return M("rough_linen", 0x6E2F2A, 0.4f);
            case "buku_b": return M("rough_linen", 0x2F4A3C, 0.4f);
            case "buku_c": return M("rough_linen", 0x8A7748, 0.4f);
            case "baterai": return Mat("Baterai", 0x1C1F22, 0.35f, 0.62f, 0.12f);
            case "baterai_cincin": return Mat("Baterai Cincin", 0xC9783A, 0.55f, 0.6f, 0.16f);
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
        clutterSeed = 0;
        Directory.CreateDirectory(PrefabDir);
        Directory.CreateDirectory(MaterialDir);
        AssetDatabase.Refresh();
        EnsureLayer(MapLayer);
        EnsureLayer(Jumpscare.LayerName);

        var wall = SavePart("Dinding", root =>
        {
            Box(root, "Dinding", new Vector3(0, WallHeight / 2, 0), new Vector3(WallLength, WallHeight, WallThickness), WallMat);
            Trim(root, 0, Cell);
        });
        var post = SavePart("Tiang", root =>
        {
            Box(root, "Tiang", new Vector3(0, WallHeight / 2, 0), new Vector3(WallThickness, WallHeight, WallThickness), WallMat);
            // Sedikit lebih besar daripada lis dinding: permukaan yang berhimpitan persis akan berkedip.
            foreach (var (y, tall, wide) in new[] { (0.077f, 0.154f, 0.048f), (WallHeight - 0.052f, 0.104f, 0.068f) })
                UnityEngine.Object.DestroyImmediate(Box(root, "Lis", new Vector3(0, y, 0),
                    new Vector3(WallThickness + wide, tall, WallThickness + wide), Skirting).GetComponent<Collider>());
        });
        var floor = SavePart("Lantai", root =>
            Box(root, "Lantai", new Vector3(0, -0.05f, 0), new Vector3(Cell, 0.1f, Cell), Floor7Art.Surface("LantaiLorong", "floor_tiles_06", new Color(0.62f, 0.58f, 0.54f), 2.6f, true, "cobblestone_floor_08")));
        var ceiling = SavePart("Plafon", BuildCeiling);
        var lamp = SavePart("Lampu", BuildLamp);
        var doorway = SavePart("Pintu", BuildDoorway);
        var lift = SavePart("Lift", BuildLift);
        var key = SavePart("Kunci", BuildKey);
        var coin = SavePart("Koin", BuildCoin);
        var battery = SavePart("Baterai", BuildBattery);
        var note = SavePart("Catatan", BuildNote);
        BuildRipple();
        SavePart("Koin Lempar", BuildThrownCoin);
        var locker = SavePart("Loker", root => BuildLocker(root, "loker"));
        var wardrobe = SavePart("Lemari Sembunyi", root => BuildLocker(root, "lemari"));
        var rooms = CreateRooms(locker, wardrobe);
        var decor = new[]
        {
            WallDecor("hanging_picture_frame_01", 1.2f, 0.5f, 0.7f, 0.03f), WallDecor("wall_clock", 1.85f, 0.32f, 0.32f, 0.05f),
            WallDecor("ornate_mirror_01", 1.15f, 0.5f, 0.75f, 0.04f), WallDecor("fancy_picture_frame_01", 1.3f, 0.75f, 0.58f, 0.03f),
            WallDecor("hanging_picture_frame_02", 1.35f, 0.75f, 0.5f, 0.03f), WallDecor("postcard_set_01", 1.3f, 0.62f, 0.5f, 0.01f),
        };
        var photo = BuildPhoto();
        var rubble = new[] { Prop("Puing A", "puing_a"), Prop("Puing B", "puing_b"), Prop("Puing C", "puing_c") };
        var chain = Prop("Rantai", "rantai");

        var mapCell = SavePart("Peta Sel", root =>
            MapPiece(root, -2f, new Vector2(Cell, Cell), Unlit("PetaLorong", 0x565D65)));
        var mapWall = SavePart("Peta Dinding", root =>
            MapPiece(root, -1.9f, new Vector2(Cell + 0.3f, 0.3f), Unlit("PetaDinding", 0x0E1013)));

        SavePart("Lantai7", root =>
        {
            var surface = root.gameObject.AddComponent<NavMeshSurface>();
            surface.overrideVoxelSize = true;
            surface.voxelSize = 0.1f;
            root.gameObject.AddComponent<LightDistanceCuller>();
            var b = root.gameObject.AddComponent<FloorBuilder>();
            root.gameObject.AddComponent<LampEffects>();
            root.gameObject.AddComponent<RoomScout>();
            root.gameObject.AddComponent<CurseDirector>().grade = DungeonVolume(root);
            var ambience = root.gameObject.AddComponent<Ambience>();
            ambience.stages = new[]
            {
                new Ambience.Stage { loop = Clip("Latar0.wav"), volume = 0.35f, accents = new[] { Clip("Tetes.wav") } },
                new Ambience.Stage { loop = Clip("Latar1.wav"), volume = 0.4f, accents = new[] { Clip("Retak.wav"), Clip("Bisik.wav"), Clip("Tetes.wav") } },
                new Ambience.Stage { loop = Clip("Latar2.wav"), volume = 0.5f, accents = new[] { Clip("Retak.wav"), Clip("Isak.wav"), Clip("Bisik.wav") } },
                new Ambience.Stage { loop = Clip("Latar3.wav"), volume = 0.7f, accents = new[] { Clip("Retak.wav"), Clip("Isak.wav") } },
            };
            b.corridorSets = CorridorSets(); b.wallDecor = decor; b.photoPrefab = photo; b.rubble = rubble; b.chainPrefab = chain;
            var blackout = root.gameObject.AddComponent<BlackoutDirector>();
            blackout.audioSource = root.gameObject.AddComponent<AudioSource>();
            blackout.audioSource.playOnAwake = false;
            blackout.warningClip = Clip("Listrik.wav");
            b.mapCellPrefab = mapCell; b.mapWallPrefab = mapWall;
            b.mapRoomMaterial = Unlit("PetaRuangan", 0x323A44);
            b.mapLobbyMaterial = Unlit("PetaLobi", 0x2C5570);
            b.mapDoorMaterial = Unlit("PetaPintu", 0xD8A040);
            b.wallPrefab = wall; b.postPrefab = post; b.floorPrefab = floor; b.ceilingPrefab = ceiling;
            b.lampPrefab = lamp; b.doorwayPrefab = doorway; b.liftPrefab = lift;
            b.keyPrefab = key; b.coinPrefab = coin; b.batteryPrefab = battery; b.notePrefab = note; b.lockerPrefab = locker; b.roomPrefabs = rooms;
        });
        AssetDatabase.SaveAssets();
        Debug.Log("Floor7: prefab selesai dibuat.");
    }

    public const string MapLayer = "Peta";

    /// <summary>Peta HP dan jumpscare punya layer sendiri supaya hanya kameranya yang melihat.</summary>
    static void EnsureLayer(string name)
    {
        if (LayerMask.NameToLayer(name) >= 0) return;
        var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tags.FindProperty("layers");
        for (int i = 7; i < layers.arraySize; i++)
        {
            var slot = layers.GetArrayElementAtIndex(i);
            if (!string.IsNullOrEmpty(slot.stringValue)) continue;
            slot.stringValue = name;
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
            // Bukan None: URP mematikan pendar bahan yang tandanya None saat diperiksa ulang.
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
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
        quad.GetComponent<Renderer>().sharedMaterial = Floor7Art.Surface("Plafon", "plastered_wall_04", new Color(1.5f, 1.45f, 1.36f), 3f, true, "castle_wall_slates");
    }

    static void BuildLamp(Transform root)
    {
        var electric = Group(root, "Listrik");
        foreach (var part in new[] { "Kaca", "Rumah" })
            Part("lampu", part, electric, new Vector3(0, WallHeight, 0)).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var light = Group(root, "Cahaya", new Vector3(0, WallHeight - 0.15f, 0)).gameObject.AddComponent<Light>();
        light.transform.localRotation = Quaternion.Euler(90, 0, 0);
        // Lampu sorot ke bawah: bayangannya jauh lebih murah daripada lampu titik dan tidak menembus dinding.
        light.type = LightType.Spot;
        light.spotAngle = 170f;
        light.innerSpotAngle = 158f;
        light.range = 10f;
        light.intensity = 13f;
        light.color = new Color(1f, 0.82f, 0.6f);
        light.shadows = LightShadows.Soft;
        light.shadowNearPlane = 0.2f;

        var fire = Group(root, "Lentera", new Vector3(0, WallHeight, 0));
        var lantern = (GameObject)PrefabUtility.InstantiatePrefab(Floor7Art.Model("lantern_chandelier_01"), fire);
        lantern.transform.localScale = Vector3.one * 0.85f;
        var top = RenderBounds(lantern).max.y;
        lantern.transform.position += Vector3.up * (WallHeight - top);
        foreach (var r in lantern.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var lamp = root.gameObject.AddComponent<CurseLamp>();
        lamp.source = light;
        lamp.electric = electric.gameObject;
        lamp.glow = electric.Find("Kaca").GetComponent<Renderer>();
        lamp.fire = fire.gameObject;
        lamp.flames = Flames(fire, new Vector3(0, -0.62f, 0));
        lamp.fireHeight = WallHeight - 0.72f;
        fire.gameObject.SetActive(false);
    }

    static ParticleSystem Flames(Transform parent, Vector3 position)
    {
        var ps = Group(parent, "Api", position).gameObject.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
        main.startSpeed = 0.16f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.4f), new Color(1f, 0.5f, 0.18f));
        main.maxParticles = 16;
        main.playOnAwake = true;
        var emission = ps.emission;
        emission.rateOverTime = 18f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 4f;
        shape.radius = 0.02f;
        shape.rotation = new Vector3(-90, 0, 0);
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0.7f, 1, 0.1f));
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = FlameMaterial();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return ps;
    }

    static Material FlameMaterial()
    {
        const string path = MaterialDir + "/Api.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Surfaces/lidah_api.png"));
        mat.SetColor("_BaseColor", new Color(2.2f, 1.7f, 1.2f, 1f));
        mat.SetFloat("_Surface", 1);
        mat.SetFloat("_Blend", 2);
        mat.SetFloat("_SrcBlend", 5);
        mat.SetFloat("_DstBlend", 1);
        mat.SetFloat("_ZWrite", 0);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = 3000;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    /// <summary>Hiasan dinding: titik asal di lantai, punggung menempel ke dinding di belakangnya.</summary>
    static GameObject WallDecor(string model, float height, float width, float tall, float depth) =>
        SavePart("Hiasan " + model, root =>
        {
            var sketch = new RoomSketch(root);
            sketch.Decor(model, 0, height, depth / 2, width, tall, depth);
        });

    static GameObject BuildPhoto() => SavePart("Hiasan Foto Ibu", root =>
    {
        Part("bingkai", "Bingkai", root, new Vector3(0, 1.25f, 0.02f));
        var picture = Part("bingkai", "Foto", root, new Vector3(0, 1.25f, 0.02f));
        var photo = root.gameObject.AddComponent<CursePhoto>();
        photo.picture = picture.GetComponent<Renderer>();
        photo.stages = new Material[4];
        for (int i = 0; i < 4; i++)
        {
            string path = $"{MaterialDir}/FotoIbu{i}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Surfaces/foto/foto_{i}.jpg"));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.35f);
            EditorUtility.SetDirty(mat);
            photo.stages[i] = mat;
        }
        picture.GetComponent<Renderer>().sharedMaterial = photo.stages[0];
    });

    static CurseProp Prop(string name, string model) => SavePart(name, root =>
    {
        Part(model, null, root);
        root.gameObject.AddComponent<CurseProp>();
    }).GetComponent<CurseProp>();

    static void DoorFrame(Transform root, float width, float height)
    {
        float side = (WallLength - width) / 2;
        float x = width / 2 + side / 2;
        Box(root, "Sisi Kiri", new Vector3(-x, WallHeight / 2, 0), new Vector3(side, WallHeight, WallThickness), WallMat);
        Box(root, "Sisi Kanan", new Vector3(x, WallHeight / 2, 0), new Vector3(side, WallHeight, WallThickness), WallMat);
        Box(root, "Atas", new Vector3(0, (WallHeight + height) / 2, 0), new Vector3(width, WallHeight - height, WallThickness), WallMat);
        // Lis berhenti di tepi kusen.
        const float frame = 0.11f;
        Trim(root, -x - frame / 2 - 0.05f, side - frame + 0.1f);
        Trim(root, x + frame / 2 + 0.05f, side - frame + 0.1f);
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

    /// <summary>Merebahkan model: sisi tertipisnya ke atas, sisi terpanjangnya di sumbu X, dan alasnya tepat di titik asal.</summary>
    static Transform Lay(Transform parent, string modelPath, float length)
    {
        var turn = Group(parent, "Rebah");
        Visual(turn, modelPath, length);
        var size = RenderBounds(turn.gameObject).size;
        if (size.x <= size.y && size.x <= size.z) turn.localRotation = Quaternion.Euler(0, 0, 90);
        else if (size.z <= size.y) turn.localRotation = Quaternion.Euler(90, 0, 0);
        size = RenderBounds(turn.gameObject).size;
        if (size.z > size.x) turn.localRotation = Quaternion.Euler(0, 90, 0) * turn.localRotation;
        var b = RenderBounds(turn.gameObject);
        turn.position += parent.position - new Vector3(b.center.x, b.min.y, b.center.z);
        return turn;
    }

    static void BuildKey(Transform root)
    {
        Lay(root, "Assets/3D Models/ExitKey/ExitKey.fbx", 0.17f);
        var box = root.gameObject.AddComponent<BoxCollider>();
        box.size = Vector3.one * 0.3f;
        box.isTrigger = true;
        root.gameObject.AddComponent<KeyItem>();
        // Kilau kecil supaya kunci bisa ditemukan di ruangan gelap.
        var glow = Group(root, "Kilau", Vector3.up * 0.12f).gameObject.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.range = 0.6f;
        glow.intensity = 0.14f;
        glow.color = new Color(1f, 0.8f, 0.35f);
    }

    /// <summary>Dua baterai senter yang tergeletak bersebelahan.</summary>
    static void BuildBattery(Transform root)
    {
        Part("baterai", null, root, new Vector3(0, 0, -0.022f), 3);
        Part("baterai", null, root, new Vector3(0.012f, 0, 0.024f), 172);
        root.gameObject.AddComponent<BatteryItem>().pickupClip = Clip("Baterai.wav");
    }

    /// <summary>Selembar kertas bertulisan yang pernah dilipat tiga.</summary>
    static void BuildNote(Transform root)
    {
        const string path = PrefabDir + "/Kertas Catatan.asset";
        const float w = 0.075f, h = 0.095f;
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            mesh = new Mesh();
            float[] z = { -h, -h / 3, h / 3, h }, y = { 0.012f, 0.002f, 0.009f, 0.001f }, v = { 0, 0.335f, 0.665f, 1 };
            mesh.vertices = Enumerable.Range(0, 8).Select(i => new Vector3(i % 2 == 0 ? -w : w, y[i / 2] + (i % 2) * 0.003f, z[i / 2])).ToArray();
            mesh.uv = Enumerable.Range(0, 8).Select(i => new Vector2(i % 2, v[i / 2])).ToArray();
            mesh.triangles = Enumerable.Range(0, 3).SelectMany(i => new[] { 0, 2, 1, 1, 2, 3 }.Select(k => k + i * 2)).ToArray();
            mesh.RecalculateNormals();
            AssetDatabase.CreateAsset(mesh, path);
        }
        var sheet = Group(root, "Kertas").gameObject;
        sheet.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mat = Mat("Kertas Catatan", 0xFFFFFF, 0f, 0.05f, 0.22f);
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Custom/catatan.png");
        mat.SetTexture("_BaseMap", texture);
        mat.SetTexture("_EmissionMap", texture);
        mat.SetFloat("_AlphaClip", 1);
        mat.EnableKeyword("_ALPHATEST_ON");
        mat.SetFloat("_Cull", 0);
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        sheet.AddComponent<MeshRenderer>().sharedMaterial = mat;
        root.gameObject.AddComponent<NoteItem>();
    }

    static void BuildThrownCoin(Transform root)
    {
        Visual(root, CoinModel, 0.11f);
        ShineCoin(root);
        var ball = root.gameObject.AddComponent<SphereCollider>();
        ball.radius = 0.055f;
        ball.sharedMaterial = CoinBounce();
        var rb = root.gameObject.AddComponent<Rigidbody>();
        rb.mass = 0.1f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        var trail = root.gameObject.AddComponent<TrailRenderer>();
        trail.time = 0.22f;
        trail.minVertexDistance = 0.05f;
        trail.widthCurve = AnimationCurve.Linear(0, 0.045f, 1, 0f);
        trail.colorGradient = Fade(new Color(1f, 0.78f, 0.35f), 0.45f, 0f);
        trail.sharedMaterial = Glowing("Cahaya Koin", null, Color.white);
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var coin = root.gameObject.AddComponent<ThrownCoin>();
        coin.source = Speaker(root, 25f);
        coin.landClip = Clip("KoinJatuh.wav");
        coin.settleClip = Clip("KoinPutar.wav");
        coin.ripplePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/Riak Bunyi.prefab").GetComponent<Ripple>();
    }

    const string CoinModel = "Assets/3D Models/Coins/lp.fbx";

    static PhysicsMaterial CoinBounce()
    {
        const string path = MaterialDir + "/Koin.physicMaterial";
        var m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
        if (m == null)
        {
            m = new PhysicsMaterial();
            AssetDatabase.CreateAsset(m, path);
        }
        m.bounciness = 0.45f;
        m.bounceCombine = PhysicsMaterialCombine.Maximum;
        m.dynamicFriction = m.staticFriction = 0.5f;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Gradient Fade(Color c, float from, float to)
    {
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(c, 0), new GradientColorKey(c, 1) }, new[] { new GradientAlphaKey(from, 0), new GradientAlphaKey(to, 1) });
        return g;
    }

    /// <summary>Material cahaya tipis yang ditambahkan ke gambar di belakangnya.</summary>
    static Material Glowing(string name, string texture, Color color)
    {
        string path = $"{MaterialDir}/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        if (texture != null) mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texture));
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Surface", 1);
        mat.SetFloat("_Blend", 2);
        mat.SetFloat("_SrcBlend", 5);
        mat.SetFloat("_DstBlend", 1);
        mat.SetFloat("_ZWrite", 0);
        mat.SetFloat("_Cull", 0);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = 3000;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    /// <summary>Lingkaran bercahaya yang rebah di permukaan; sisi depannya menghadap -Z.</summary>
    static GameObject Ring(Transform parent, string name, Color color)
    {
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = name;
        quad.transform.SetParent(parent, false);
        UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
        var r = quad.GetComponent<Renderer>();
        r.sharedMaterial = Glowing(name, "Assets/Art/UI/cincin.png", color);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return quad;
    }

    static void BuildRipple()
    {
        var ring = Ring(null, "Riak Bunyi", new Color(1f, 0.8f, 0.45f, 0.5f));
        ring.AddComponent<Ripple>();
        PrefabUtility.SaveAsPrefabAsset(ring, $"{PrefabDir}/Riak Bunyi.prefab");
        UnityEngine.Object.DestroyImmediate(ring);
    }

    static void BuildCoin(Transform root)
    {
        Lay(root, CoinModel, 0.1f);
        ShineCoin(root);
        var ball = root.gameObject.AddComponent<SphereCollider>();
        ball.center = new Vector3(0, 0.5f, 0);
        ball.radius = 0.6f;
        ball.isTrigger = true;
        root.gameObject.AddComponent<CoinItem>().glint = Glint(root);
    }

    /// <summary>Kilatan kecil sesekali, supaya koin yang tergeletak di lantai gelap tertangkap mata dari jauh.</summary>
    static GameObject Glint(Transform root)
    {
        var group = Group(root, "Kilau").gameObject;
        var pool = GameObject.CreatePrimitive(PrimitiveType.Quad);
        pool.name = "Pendar";
        UnityEngine.Object.DestroyImmediate(pool.GetComponent<Collider>());
        pool.transform.SetParent(group.transform, false);
        pool.transform.localPosition = new Vector3(0, 0.012f, 0);
        pool.transform.localRotation = Quaternion.Euler(90, 0, 0);
        pool.transform.localScale = Vector3.one * 0.7f;
        var glow = pool.GetComponent<MeshRenderer>();
        glow.sharedMaterial = Glowing("Pendar Koin", "Assets/Art/UI/pendar.png", new Color(1f, 0.66f, 0.26f, 0.3f));
        glow.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var p = Group(group.transform, "Kilat", new Vector3(0, 0.05f, 0)).gameObject.AddComponent<ParticleSystem>();
        var main = p.main;
        main.duration = 2.2f;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = 0.9f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.34f, 0.5f);
        main.startRotation = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
        main.startColor = new Color(1f, 0.86f, 0.55f, 0.9f);
        main.maxParticles = 3;
        var emission = p.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1), new ParticleSystem.Burst(0.55f, 1) });
        var shape = p.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.03f;
        shape.rotation = new Vector3(90, 0, 0);
        var size = p.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0), new Keyframe(0.4f, 1), new Keyframe(1, 0)));
        var spin = p.rotationOverLifetime;
        spin.enabled = true;
        spin.z = 0.8f;
        var r = p.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = Glowing("Kilat Koin", "Assets/Art/UI/kilat.png", new Color(2.6f, 2.2f, 1.5f));
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return group;
    }
}
