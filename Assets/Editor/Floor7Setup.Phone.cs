using System.Linq;
using SeventhFloor;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// HP di tangan pemain: modelnya, isi layarnya, dan pendar Angel yang melambat.
public static partial class Floor7Setup
{
    const string PhoneDir = "Assets/Art/HP";
    const int ScreenWidth = 816, ScreenHeight = 1700;
    /// <summary>HP dan tangan hanya diterangi lampunya sendiri, supaya senter di sebelahnya tidak menyilaukan.</summary>
    const uint HandLayer = 1u << 1;

    static RenderTexture PhoneScreen()
    {
        const string path = PhoneDir + "/Layar HP.renderTexture";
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
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{PhoneDir}/{file}_warna.png"));
        mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{PhoneDir}/{file}_normal.png"));
        mat.EnableKeyword("_NORMALMAP");
        return mat;
    }

    /// <summary>Kaca retak di depan layar; terlihat juga di bingkainya yang hitam.</summary>
    static Material CrackedGlass()
    {
        const string file = PhoneDir + "/hp_retak.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(file);
        if (!importer.alphaIsTransparency || importer.maxTextureSize < 2048)
        {
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
        }
        var mat = Unlit("HP Retak", 0xFFFFFF);
        mat.SetColor("_BaseColor", new Color(1, 1, 1, 0.8f));
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(file));
        mat.SetFloat("_Surface", 1);
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void SetupMap(GameObject player)
    {
        // Tablet dari game lama menempel di badan pemain dan layarnya membuat peta gepeng.
        foreach (var t in player.GetComponentsInChildren<Transform>(true).Where(t => t != null && t.name == "iPad Pro 2018").ToList())
            Object.DestroyImmediate(t.gameObject);
        var phone = Object.FindFirstObjectByType<PhoneController>();
        SetupDevice(player.GetComponentInChildren<Camera>().transform, phone);

        int layer = LayerMask.NameToLayer(MapLayer);
        var map = Object.FindFirstObjectByType<MinimapCamera>();
        var cam = Ensure<Camera>(map.gameObject);
        cam.orthographic = true;
        cam.cullingMask = 1 << layer;
        cam.targetTexture = map.targetTexture = PhoneScreen();
        map.viewSize = 17f;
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
        SetupScreen(map, cam, layer, phone);
    }

    static void SetupDevice(Transform view, PhoneController phone)
    {
        foreach (var past in new[] { "Tablet", "HP" })
            if (view.Find(past) != null) Object.DestroyImmediate(view.Find(past).gameObject);
        var hold = Group(view, "HP", new Vector3(0.05f, -0.007f, 0.114f));
        // Didekatkan sekaligus dikecilkan: tampak sama besar, tetapi tidak menembus dinding di depan pemain.
        hold.localScale = Vector3.one * 0.62f;
        hold.localRotation = Quaternion.Euler(-4f, 11f, -2.5f);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{PhoneDir}/hp_tangan.fbx"), hold);
        model.transform.localRotation = Quaternion.Euler(0, 180, 0);

        var screen = Unlit("Layar HP", 0xFFFFFF);
        screen.SetTexture("_BaseMap", PhoneScreen());
        EditorUtility.SetDirty(screen);
        var cracked = CrackedGlass();
        Material For(string slot)
        {
            if (slot.StartsWith("HPLogam")) return Mat("HP Bodi", 0x17181A, 0.75f, 0.42f);
            if (slot.StartsWith("HPKaca")) return Mat("HP Kaca", 0x040405, 0f, 0.86f);
            if (slot.StartsWith("HPLayar")) return screen;
            if (slot.StartsWith("HPRetak")) return cracked;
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
            Lamp("Cahaya Layar", new Vector3(0.0f, 0.0f, -0.07f), new Color(0.72f, 0.84f, 1f), 0.0028f, 0.3f, HandLayer),
            Lamp("Cahaya Ruangan", new Vector3(-0.35f, 0.3f, -0.15f), new Color(1f, 0.74f, 0.52f), 0.026f, 1.2f, HandLayer),
            Lamp("Pantulan ke Ruangan", new Vector3(0f, 0f, -0.25f), cold, 0.35f, 3.5f, 1u),
        };
        phone.source = Ensure<AudioSource>(phone.gameObject);
        phone.source.playOnAwake = false;
        phone.raiseClip = Clip("HP.wav");
        phone.stowedOffset = new Vector3(0.03f, -0.17f, 0.012f);
        phone.stowedTilt = new Vector3(34f, -12f, -16f);
        phone.motion = 0.55f;
        phone.isSignalLost = false;
        EditorUtility.SetDirty(phone);
    }

    /// <summary>Isi layar HP 816 x 1700: peta, bilah status, kartu tempat, dan pesan masuk.</summary>
    static void SetupScreen(MinimapCamera map, Camera cam, int layer, PhoneController phone)
    {
        const string name = "Layar HP";
        foreach (var past in new[] { "Layar Tablet", name })
            if (GameObject.Find(past) != null) Object.DestroyImmediate(GameObject.Find(past));
        var root = new GameObject(name, typeof(Canvas));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 2f;
        var ui = root.AddComponent<PhoneMap>();
        ui.map = map;
        ui.liftIcon = Icon("lift");
        ui.keyIcon = Icon("kunci");
        Vector2 middle = Vector2.one * 0.5f, top = new Vector2(0.5f, 1), bottom = new Vector2(0.5f, 0), left = new Vector2(0, 0.5f), right = new Vector2(1, 0.5f), corner = new Vector2(0, 1);
        var glass = new Color(0.04f, 0.046f, 0.056f, 0.94f);

        ui.area = Rect("Area Peta", root.transform, Vector2.zero, Vector2.one, new Vector2(0, 60), new Vector2(0, -340));
        var blip = Rect("Tanda", ui.area, middle, middle, Vector2.zero, Vector2.one * 88f);
        blip.gameObject.AddComponent<CanvasGroup>();
        ui.blipTemplate = blip.gameObject.AddComponent<MapBlip>();
        ui.blipTemplate.back = Picture("Alas", blip, "titik", new Color(0.03f, 0.035f, 0.045f, 0.9f), middle, Vector2.zero, Vector2.one * 98f);
        ui.blipTemplate.icon = Picture("Ikon", blip, "lift", Color.white, middle, Vector2.zero, Vector2.one * 62f);
        ui.blipTemplate.letter = Text("Huruf", blip, Sans, 66, Color.white, middle, Vector2.zero, Vector2.one * 88f, TextAlignmentOptions.Center);
        ui.blipTemplate.label = Text("Nama", blip, Sans, 46, Color.white, middle, Vector2.zero, new Vector2(210, 110), TextAlignmentOptions.Center);
        ui.blipTemplate.label.lineSpacing = -30f;
        blip.gameObject.SetActive(false);

        map.staticImage = Rect("Statis", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<RawImage>();
        map.staticImage.raycastTarget = false;
        ui.warningText = Text("Peringatan", root.transform, Sans, 62, new Color(1f, 0.28f, 0.22f), top, new Vector2(0, -400), new Vector2(780, 80), TextAlignmentOptions.Center, "SINYAL TERGANGGU", 6f);

        // Bilah status. Jamnya berhenti di 00.07.
        var bar = Picture("Bilah Status", root.transform, null, glass, top, Vector2.zero, new Vector2(ScreenWidth, 92)).transform;
        Text("Layanan", bar, Sans, 44, Dim, left, new Vector2(40, -2), new Vector2(330, 54), TextAlignmentOptions.Left, "Tidak ada layanan");
        Text("Jam", bar, Sans, 56, Bone, middle, new Vector2(14, -2), new Vector2(160, 60), TextAlignmentOptions.Center, "00.07", 2f);
        ui.signalBars = Enumerable.Range(0, 4).Select(i =>
            Picture($"Sinyal {i + 1}", bar, null, Bone, new Vector2(1, 0), new Vector2(-136 - (3 - i) * 14, 30), new Vector2(9, 12 + i * 8))).ToArray();
        var battery = Picture("Baterai", bar, null, new Color(1, 1, 1, 0.25f), right, new Vector2(-50, 0), new Vector2(66, 32)).transform;
        Picture("Isi", battery, null, new Color(0.9f, 0.2f, 0.15f), left, new Vector2(4, 0), new Vector2(9, 24));
        Picture("Kutub", bar, null, new Color(1, 1, 1, 0.4f), right, new Vector2(-43, 0), new Vector2(5, 14));

        // Kompas di pojok kanan atas peta: huruf U berputar menunjuk utara.
        var compass = Picture("Kompas", root.transform, "titik", new Color(0.03f, 0.035f, 0.045f, 0.9f), Vector2.one, new Vector2(-26, -118), Vector2.one * 128f);
        ui.north = Rect("Utara", compass.transform, middle, middle, Vector2.zero, Vector2.one * 108f);
        Text("U", ui.north, Sans, 52, new Color(1f, 0.36f, 0.3f), top, new Vector2(0, 2), new Vector2(60, 60), TextAlignmentOptions.Center, "U");
        Picture("Jarum", ui.north, null, new Color(1, 1, 1, 0.5f), middle, new Vector2(0, -22), new Vector2(6, 32));

        // Jempol menutupi sisi kanan bawah, jadi semua keterangan rata kiri.
        var info = Picture("Kartu Tempat", root.transform, null, glass, bottom, Vector2.zero, new Vector2(ScreenWidth, 330)).transform;
        Picture("Garis", info, null, new Color(0.55f, 0.11f, 0.09f), top, Vector2.zero, new Vector2(ScreenWidth, 4));
        ui.placeText = Text("Tempat", info, Serif, 84, Bone, corner, new Vector2(52, -34), new Vector2(620, 100), TextAlignmentOptions.TopLeft);
        ui.placeText.textWrappingMode = TextWrappingModes.NoWrap;
        ui.detailText = Text("Keterangan", info, Sans, 50, Dim, corner, new Vector2(54, -140), new Vector2(620, 60), TextAlignmentOptions.TopLeft);
        ui.keySlots = Enumerable.Range(0, 3).Select(i => Picture($"Kunci {i + 1}", info, "kunci", Bone, corner, new Vector2(48 + i * 84, -222), Vector2.one * 74f)).ToArray();

        // Pesan masuk, menutupi bagian atas peta.
        var banner = Picture("Pesan", root.transform, "kartu", new Color(0.13f, 0.14f, 0.16f, 0.98f), top, new Vector2(0, -112), new Vector2(ScreenWidth - 56, 250));
        banner.type = Image.Type.Sliced;
        var inbox = root.AddComponent<PhoneInbox>();
        inbox.phone = phone;
        inbox.banner = banner.rectTransform;
        inbox.group = banner.gameObject.AddComponent<CanvasGroup>();
        var face = Picture("Foto", banner.transform, "titik", new Color(0.45f, 0.36f, 0.3f), corner, new Vector2(30, -30), Vector2.one * 92f);
        Text("Inisial", face.transform, Serif, 60, Bone, middle, new Vector2(0, 2), Vector2.one * 90f, TextAlignmentOptions.Center, "I");
        inbox.senderText = Text("Pengirim", banner.transform, Sans, 50, Bone, corner, new Vector2(146, -28), new Vector2(380, 60), TextAlignmentOptions.TopLeft);
        inbox.timeText = Text("Waktu", banner.transform, Sans, 40, Dim, Vector2.one, new Vector2(-34, -34), new Vector2(180, 50), TextAlignmentOptions.TopRight);
        inbox.bodyText = Text("Isi", banner.transform, Sans, 56, Color.white, corner, new Vector2(146, -88), new Vector2(570, 150), TextAlignmentOptions.TopLeft);
        inbox.bodyText.lineSpacing = -12f;
        inbox.source = phone.source;
        inbox.buzzClip = Clip("Getar.wav");
        var game = Object.FindFirstObjectByType<GameManager>();
        game.inbox = inbox;
        EditorUtility.SetDirty(game);

        ui.dead = Stretch("Mati", root.transform, null, Color.black).gameObject.AddComponent<CanvasGroup>();
        ui.dead.alpha = 0f;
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
        label.phone = Object.FindFirstObjectByType<PhoneController>();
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
