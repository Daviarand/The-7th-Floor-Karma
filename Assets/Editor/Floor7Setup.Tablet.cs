using System.Linq;
using SeventhFloor;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Tablet peta: model di tangan, isi layarnya, dan pendar Angel yang melambat.
public static partial class Floor7Setup
{
    const string TabletDir = "Assets/Art/Tablet";
    const int ScreenWidth = 900, ScreenHeight = 1200;
    /// <summary>Tablet dan tangan hanya diterangi lampunya sendiri, supaya senter di sebelahnya tidak menyilaukan.</summary>
    const uint HandLayer = 1u << 1;

    static RenderTexture TabletScreen()
    {
        const string path = TabletDir + "/Layar Tablet.renderTexture";
        var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(path);
        if (rt != null) return rt;
        rt = new RenderTexture(ScreenWidth, ScreenHeight, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
        {
            useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, anisoLevel = 4, wrapMode = TextureWrapMode.Clamp
        };
        AssetDatabase.CreateAsset(rt, path);
        return rt;
    }

    static Material Textured(string name, string file, float smoothness)
    {
        var mat = Mat(name, 0xFFFFFF, 0f, smoothness);
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TabletDir}/{file}_warna.png"));
        mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TabletDir}/{file}_normal.png"));
        mat.EnableKeyword("_NORMALMAP");
        return mat;
    }

    static void SetupMap(GameObject player)
    {
        // Tablet lama menempel di badan pemain dan layarnya membuat peta gepeng.
        foreach (var t in player.GetComponentsInChildren<Transform>(true).Where(t => t != null && t.name == "iPad Pro 2018").ToList())
            Object.DestroyImmediate(t.gameObject);
        var phone = Object.FindFirstObjectByType<PhoneController>();
        SetupDevice(player.GetComponentInChildren<Camera>().transform, phone);

        int layer = LayerMask.NameToLayer(MapLayer);
        var map = Object.FindFirstObjectByType<MinimapCamera>();
        var cam = Ensure<Camera>(map.gameObject);
        cam.orthographic = true;
        cam.cullingMask = 1 << layer;
        cam.targetTexture = map.targetTexture = TabletScreen();
        map.viewSize = 19f;
        map.phone = phone;
        map.staticSource = Ensure<AudioSource>(map.gameObject);
        map.staticSource.clip = Clip("Statis.wav");
        map.staticSource.loop = true;
        map.staticSource.playOnAwake = true;
        map.staticSource.volume = 0f;
        map.backgroundColor = new Color(0.035f, 0.04f, 0.05f);

        var icon = Find(player.transform, "MinimapIcon").gameObject;
        icon.layer = layer;
        icon.GetComponent<MeshFilter>().sharedMesh = ArrowMesh();
        icon.GetComponent<Renderer>().sharedMaterial = Unlit("PetaPemain", 0xFFFFFF);
        icon.transform.localRotation = Quaternion.identity;
        icon.transform.localScale = Vector3.one * 2.6f;
        SetupScreen(map, cam, layer);
    }

    static void SetupDevice(Transform view, PhoneController phone)
    {
        var old = view.Find("Tablet");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var hold = Group(view, "Tablet", new Vector3(0.128f, -0.036f, 0.232f));
        // Didekatkan sekaligus dikecilkan: tampak sama besar, tetapi tidak menembus dinding di depan pemain.
        hold.localScale = Vector3.one * 0.58f;
        hold.localRotation = Quaternion.Euler(-7f, 13f, 0f);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{TabletDir}/tablet_tangan.fbx"), hold);
        model.transform.localRotation = Quaternion.Euler(0, 180, 0);

        var screen = Unlit("Layar Tablet", 0xFFFFFF);
        screen.SetTexture("_BaseMap", TabletScreen());
        EditorUtility.SetDirty(screen);
        Material For(string slot)
        {
            if (slot.StartsWith("TabletLogam")) return Mat("Tablet Logam", 0x2A2C30, 0.85f, 0.55f);
            if (slot.StartsWith("TabletKaca")) return Mat("Tablet Kaca", 0x050506, 0f, 0.9f);
            if (slot.StartsWith("TabletLayar")) return screen;
            return slot.StartsWith("Kulit") ? Textured("Kulit Tangan", "tangan", 0.36f) : Textured("Lengan Baju", "lengan", 0.08f);
        }
        foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
        {
            r.sharedMaterials = r.sharedMaterials.Select(m => For(m.name)).ToArray();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.renderingLayerMask = HandLayer;
        }

        Light Lamp(string name, Vector3 position, Color color, float intensity, float range, uint layers)
        {
            var light = Group(hold, name, position).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            light.gameObject.AddComponent<UniversalAdditionalLightData>().renderingLayers = layers;
            return light;
        }
        var cold = new Color(0.62f, 0.78f, 1f);
        phone.device = hold;
        phone.glows = new[]
        {
            Lamp("Cahaya Layar", new Vector3(0.02f, 0.02f, -0.1f), new Color(0.8f, 0.86f, 1f), 0.008f, 0.4f, HandLayer),
            Lamp("Cahaya Ruangan", new Vector3(-0.35f, 0.3f, -0.15f), new Color(1f, 0.74f, 0.52f), 0.05f, 1.2f, HandLayer),
            Lamp("Pantulan ke Ruangan", new Vector3(0f, 0f, -0.25f), cold, 0.35f, 3.5f, 1u),
        };
        phone.source = Ensure<AudioSource>(phone.gameObject);
        phone.source.playOnAwake = false;
        phone.raiseClip = Clip("Tablet.wav");
        phone.isSignalLost = false;
        EditorUtility.SetDirty(phone);
    }

    /// <summary>Isi layar 900 x 1200: peta, bilah status, dan kartu keterangan tempat.</summary>
    static void SetupScreen(MinimapCamera map, Camera cam, int layer)
    {
        const string name = "Layar Tablet";
        var old = GameObject.Find(name);
        if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject(name, typeof(Canvas));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 2f;
        var ui = root.AddComponent<TabletMap>();
        ui.map = map;
        ui.keyIcon = Icon("kunci");
        ui.liftIcon = Icon("lift");
        Vector2 middle = Vector2.one * 0.5f, top = new Vector2(0.5f, 1), bottom = new Vector2(0.5f, 0), left = new Vector2(0, 0.5f), right = new Vector2(1, 0.5f);
        var card = new Color(0.05f, 0.058f, 0.07f, 0.96f);

        ui.area = Rect("Area Peta", root.transform, Vector2.zero, Vector2.one, new Vector2(0, 77), new Vector2(0, -306));
        var blip = Rect("Tanda", ui.area, middle, middle, Vector2.zero, Vector2.one * 88f);
        ui.blipTemplate = blip.gameObject.AddComponent<MapBlip>();
        ui.blipTemplate.back = Picture("Alas", blip, "titik", new Color(0.03f, 0.035f, 0.045f, 0.9f), middle, Vector2.zero, Vector2.one * 98f);
        ui.blipTemplate.icon = Picture("Ikon", blip, "kunci", Color.white, middle, Vector2.zero, Vector2.one * 62f);
        ui.blipTemplate.letter = Text("Huruf", blip, Sans, 66, Color.white, middle, Vector2.zero, Vector2.one * 88f, TextAlignmentOptions.Center);
        ui.blipTemplate.label = Text("Nama", blip, Sans, 44, Color.white, middle, Vector2.zero, new Vector2(200, 100), TextAlignmentOptions.Center);
        ui.blipTemplate.label.lineSpacing = -30f;
        blip.gameObject.SetActive(false);

        map.staticImage = Rect("Statis", root.transform, Vector2.zero, Vector2.one, new Vector2(0, 77), new Vector2(0, -306)).gameObject.AddComponent<RawImage>();
        map.staticImage.raycastTarget = false;
        ui.warningText = Text("Peringatan", root.transform, Sans, 60, new Color(1f, 0.28f, 0.22f), top, new Vector2(0, -250), new Vector2(800, 80), TextAlignmentOptions.Center, "SINYAL TERGANGGU", 8f);

        // Kompas di pojok kanan atas peta: huruf U berputar menunjuk utara.
        var compass = Picture("Kompas", root.transform, "titik", new Color(0.03f, 0.035f, 0.045f, 0.9f), Vector2.one, new Vector2(-24, -100), Vector2.one * 124f);
        ui.north = Rect("Utara", compass.transform, middle, middle, Vector2.zero, Vector2.one * 104f);
        Text("U", ui.north, Sans, 50, new Color(1f, 0.36f, 0.3f), top, new Vector2(0, 2), new Vector2(60, 60), TextAlignmentOptions.Center, "U");
        Picture("Jarum", ui.north, null, new Color(1, 1, 1, 0.5f), middle, new Vector2(0, -22), new Vector2(6, 32));

        // Bilah status. Jamnya berhenti di 03.07, seperti waktu di lantai ini.
        var bar = Picture("Bilah Status", root.transform, null, card, top, Vector2.zero, new Vector2(ScreenWidth, 76)).transform;
        Text("Jam", bar, Sans, 46, Bone, left, new Vector2(36, 0), new Vector2(200, 50), TextAlignmentOptions.Left, "03.07", 2f);
        Text("Judul", bar, Sans, 40, Dim, middle, Vector2.zero, new Vector2(400, 50), TextAlignmentOptions.Center, "PETA LANTAI 7", 8f);
        ui.signalBars = Enumerable.Range(0, 4).Select(i =>
        {
            var b = Picture($"Sinyal {i + 1}", bar, null, Bone, new Vector2(1, 0), new Vector2(-172 + i * 14, 22), new Vector2(9, 12 + i * 8));
            return b;
        }).ToArray();
        var battery = Picture("Baterai", bar, null, new Color(1, 1, 1, 0.25f), right, new Vector2(-42, 0), new Vector2(58, 28)).transform;
        Picture("Isi", battery, null, Bone, left, new Vector2(3, 0), new Vector2(36, 22));
        Picture("Kutub", bar, null, new Color(1, 1, 1, 0.4f), right, new Vector2(-35, 0), new Vector2(5, 12));

        var info = Picture("Kartu Tempat", root.transform, null, card, bottom, Vector2.zero, new Vector2(ScreenWidth, 230)).transform;
        Picture("Garis", info, null, new Color(0.72f, 0.13f, 0.1f), top, Vector2.zero, new Vector2(ScreenWidth, 5));
        var corner = new Vector2(0, 1);
        ui.placeText = Text("Tempat", info, Serif, 78, Bone, corner, new Vector2(42, -34), new Vector2(600, 90), TextAlignmentOptions.TopLeft);
        ui.placeText.textWrappingMode = TextWrappingModes.NoWrap;
        ui.detailText = Text("Keterangan", info, Sans, 50, Dim, corner, new Vector2(44, -136), new Vector2(600, 60), TextAlignmentOptions.TopLeft);
        TMP_Text Count(string label, float y)
        {
            Text(label, info, Sans, 36, Dim, Vector2.one, new Vector2(-262, y - 14), new Vector2(200, 50), TextAlignmentOptions.TopRight, label, 3f);
            return Text("Nilai " + label, info, Sans, 56, Bone, Vector2.one, new Vector2(-170, y), new Vector2(90, 70), TextAlignmentOptions.TopRight);
        }
        ui.keysText = Count("KUNCI", -44);
        ui.checkedText = Count("DIPERIKSA", -126);
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        EditorUtility.SetDirty(map);
    }

    /// <summary>Nama ruangan di pojok kanan bawah HUD, seperti nama daerah di GTA.</summary>
    static void SetupZone(RectTransform hud)
    {
        var corner = new Vector2(1, 0);
        var zone = Rect("Nama Ruangan", hud, corner, corner, Vector2.zero, new Vector2(700, 130));
        zone.pivot = corner;
        zone.anchoredPosition = new Vector2(-56, 44);
        zone.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
        var label = zone.gameObject.AddComponent<ZoneLabel>();
        var shade = Picture("Alas", zone, "bayangan", new Color(0, 0, 0, 0.8f), corner, Vector2.zero, new Vector2(900, 320));
        shade.rectTransform.pivot = Vector2.one * 0.5f;
        shade.rectTransform.anchoredPosition = new Vector2(-190, 56);
        label.nameText = Text("Nama", zone, SerifItalic, 58, Bone, corner, new Vector2(0, 42), new Vector2(700, 74), TextAlignmentOptions.BottomRight);
        label.detailText = Text("Keterangan", zone, Sans, 28, Dim, corner, new Vector2(0, 4), new Vector2(700, 38), TextAlignmentOptions.BottomRight, "", 1f);
        label.tablet = Object.FindFirstObjectByType<PhoneController>();
    }

    static void SetupSlowGlow(AngelAI angel)
    {
        const string name = "Pendar Lambat";
        var old = angel.transform.Find(name);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var root = Group(angel.transform, name);
        var glow = root.gameObject.AddComponent<SlowGlow>();
        glow.angel = angel;
        glow.ring = Ring(root, "Lingkar Lambat", new Color(1f, 0.74f, 0.32f, 0.8f)).GetComponent<Renderer>();
        glow.ring.transform.localPosition = Vector3.up * 0.05f;
        glow.ring.transform.localRotation = Quaternion.Euler(90, 0, 0);
        glow.glow = Group(root, "Cahaya", new Vector3(0, 0.7f, 0.75f)).gameObject.AddComponent<Light>();
        glow.glow.type = LightType.Point;
        glow.glow.color = new Color(1f, 0.72f, 0.34f);
        glow.glow.range = 3f;
        glow.glow.shadows = LightShadows.None;
    }
}
