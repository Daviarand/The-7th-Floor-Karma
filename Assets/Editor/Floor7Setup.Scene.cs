using System.Linq;
using SeventhFloor;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

// Menyiapkan MainScene: membuang labirin lama lalu memasang lantai baru dan UI pesan.
public static partial class Floor7Setup
{
    const string MainScenePath = "Assets/Scenes/MainScene.unity";
    static readonly string[] OldParts =
        { "MazeManager", "Floor", "Floor2", "OuterWall", "Elevator", "exit_door", "Rooftop", "Atap", "Directional Light" };
    static readonly string[] OldPrefixes = { "Tembok", "Coin", "Lamp_02", "Koin", "PintuKeluar" };

    [MenuItem("Floor7/3. Buat Prefab dan Siapkan MainScene")]
    public static void All()
    {
        CreatePrefabs();
        SetupMenus();
        SetupMainScene();
    }

    /// <summary>Untuk pemeriksaan otomatis: siapkan semuanya lalu potret.</summary>
    public static void AllAndPhotos()
    {
        All();
        Floor7Preview.Capture();
    }

    [MenuItem("Floor7/2. Siapkan MainScene")]
    public static void SetupMainScene()
    {
        var scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
        foreach (var go in scene.GetRootGameObjects())
            if (OldParts.Contains(go.name) || OldPrefixes.Any(p => go.name.StartsWith(p)))
                Object.DestroyImmediate(go);

        var game = Object.FindFirstObjectByType<GameManager>();
        foreach (var name in new[] { "Lantai7", "Kunci Layar" })
            foreach (var go in scene.GetRootGameObjects().Where(g => g.name == name)) Object.DestroyImmediate(go);

        var floor = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/Lantai7.prefab"));
        floor.GetComponent<FloorBuilder>().buildOnAwake = true;

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.125f, 0.118f, 0.11f);
        // Langit bawaan tidak boleh memantul di lantai dalam ruangan.
        RenderSettings.reflectionIntensity = 0.06f;

        var player = GameObject.FindGameObjectWithTag("Player");
        SetupPlayer(player);
        SetupAngel();
        SetupMap(player);
        SetupUI(game);
        SetupGame(game, player);

        foreach (var go in scene.GetRootGameObjects())
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Floor7: MainScene siap. Isi: " + string.Join(", ", scene.GetRootGameObjects().Select(g => g.name)));
    }

    static T Ensure<T>(GameObject go) where T : Component => go.TryGetComponent<T>(out var c) ? c : go.AddComponent<T>();

    static AudioClip Clip(string file) => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Sounds/{file}");

    static void SetupPlayer(GameObject player)
    {
        var cc = player.GetComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = Vector3.zero;
        var cam = player.GetComponentInChildren<Camera>();
        cam.transform.localPosition = new Vector3(0, 0.7f, 0);
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 80f;
        cam.cullingMask = ~(1 << LayerMask.NameToLayer(MapLayer));
        Ensure<CameraShake>(cam.gameObject);
        Ensure<PlayerInteractor>(player).view = cam.transform;
        Ensure<PlayerHiding>(player);

        var move = player.GetComponent<PlayerMovement>();
        move.walkSpeed = 3.5f;
        move.runSpeed = 6f;
        move.sprintSeconds = 6f;
        move.staminaRegen = 10f;

        var old = cam.transform.Find("Senter");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var torch = Ensure<Flashlight>(player);
        torch.lamp = Group(cam.transform, "Senter", new Vector3(0.18f, -0.16f, 0.05f)).gameObject.AddComponent<Light>();
        torch.lamp.type = LightType.Spot;
        torch.lamp.color = new Color(0.93f, 0.96f, 1f);
        torch.lamp.innerSpotAngle = 8f;
        torch.lamp.shadows = LightShadows.Soft;
        torch.lamp.shadowNearPlane = 0.1f;
        torch.lamp.enabled = false;
        torch.clickClip = Clip("Senter.wav");
        if (torch.source == null)
        {
            torch.source = player.AddComponent<AudioSource>();
            torch.source.playOnAwake = false;
        }
        SetupThrower(player, cam);

        var heart = Ensure<Heartbeat>(player);
        heart.beat = Clip("Jantung.wav");
        if (heart.source == null)
        {
            heart.source = player.AddComponent<AudioSource>();
            heart.source.playOnAwake = false;
        }
    }

    static void SetupAngel()
    {
        var angel = GameObject.Find("WeepingAngel");
        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(angel);
        // Diaktifkan oleh AngelAI setelah lantai selesai dibangun.
        angel.GetComponent<NavMeshAgent>().enabled = false;
        angel.transform.position = Vector3.zero;
        var ai = Ensure<AngelAI>(angel);
        ai.visual = angel.GetComponentInChildren<DoctorVisual>(true);
        if (ai.scrapeSource == null) ai.scrapeSource = Speaker(angel.transform, 18f);
        ai.scrapeSource.clip = Clip("Gesek.wav");
        ai.scrapeSource.loop = true;
        ai.scrapeSource.playOnAwake = true;
        ai.scrapeSource.volume = 0f;

        // Pintu setinggi 2,2 m, jadi Angel harus lebih pendek dari itu dalam semua pose.
        float top = angel.GetComponentsInChildren<Renderer>(true).Max(r => Top(r));
        var body = ai.visual.transform;
        body.localScale *= 2.1f / top;
        body.localPosition *= 2.1f / top;

        var stone = new[] { Floor7Art.AngelStone("badan"), Floor7Art.AngelStone("wajah"), Floor7Art.AngelStone("sayap") };
        foreach (var r in angel.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.sharedMaterials = stone;
    }

    static Mesh ArrowMesh()
    {
        const string path = PrefabDir + "/PanahPeta.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh != null) return mesh;
        mesh = new Mesh
        {
            vertices = new[] { new Vector3(0, 0, 0.7f), new Vector3(0.5f, 0, -0.6f), new Vector3(0, 0, -0.3f), new Vector3(-0.5f, 0, -0.6f) },
            triangles = new[] { 0, 1, 2, 0, 2, 3 }
        };
        mesh.RecalculateNormals();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static float Top(Renderer r)
    {
        // Pose yang tidak aktif belum punya bounds, jadi dihitung dari mesh-nya.
        var mesh = r is SkinnedMeshRenderer skin ? skin.sharedMesh : r.GetComponent<MeshFilter>().sharedMesh;
        return mesh.vertices.Max(v => r.transform.TransformPoint(v).y);
    }

    static void SetupMap(GameObject player)
    {
        int layer = LayerMask.NameToLayer(MapLayer);
        var map = Object.FindFirstObjectByType<MinimapCamera>();
        var cam = Ensure<Camera>(map.gameObject);
        cam.orthographic = true;
        cam.cullingMask = 1 << layer;
        map.viewSize = 10f;
        map.phone = Object.FindFirstObjectByType<PhoneController>();
        map.staticSource = Ensure<AudioSource>(map.gameObject);
        map.staticSource.clip = Clip("Statis.wav");
        map.staticSource.loop = true;
        map.staticSource.playOnAwake = true;
        map.staticSource.volume = 0f;
        map.backgroundColor = new Color(0.04f, 0.06f, 0.08f);

        // Layar HP memakai UV terbalik, jadi gambarnya dibalik lagi supaya kiri tetap kiri.
        var screen = AssetDatabase.LoadAssetAtPath<Material>("Assets/3D Models/Materials/Minimap Texture.mat");
        screen.SetTextureScale("_BaseMap", new Vector2(-1, 1));
        screen.SetTextureOffset("_BaseMap", new Vector2(1, 0));
        EditorUtility.SetDirty(screen);

        var icon = Find(player.transform, "MinimapIcon").gameObject;
        icon.layer = layer;
        icon.GetComponent<MeshFilter>().sharedMesh = ArrowMesh();
        icon.GetComponent<Renderer>().sharedMaterial = Unlit("PetaPemain", 0xFF4030);
        icon.transform.localRotation = Quaternion.identity;
        icon.transform.localScale = Vector3.one * 1.6f;
    }

    static Transform Find(Transform root, string name) =>
        root.GetComponentsInChildren<Transform>(true).First(t => t.name == name);

    static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 position, Vector2 size)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        return rt;
    }

    static TMP_Text Label(string name, Transform parent, TMP_FontAsset font, float size, Vector2 anchor, Vector2 position, Vector2 box, TextAlignmentOptions align)
    {
        var rt = Rect(name, parent, anchor, anchor, position, box);
        rt.pivot = anchor;
        rt.anchoredPosition = position;
        var text = rt.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = size;
        text.alignment = align;
        text.raycastTarget = false;
        text.text = "";
        return text;
    }

    static void SetupGame(GameManager game, GameObject player)
    {
        var canvas = GameObject.Find("Canvas").transform;
        game.playerScript = player.GetComponent<PlayerMovement>();
        game.angel = Object.FindFirstObjectByType<AngelAI>();
        game.phoneScript = Object.FindFirstObjectByType<PhoneController>();
        game.cameraShake = player.GetComponentInChildren<CameraShake>();
        var cam = player.GetComponentInChildren<Camera>();
        SetupLook(cam);
        game.jumpscare = SetupJumpscare(cam, game.angel);
        game.grab = Ensure<AngelGrab>(cam.gameObject);
        game.hud = Ensure<CanvasGroup>(canvas.gameObject);
        game.sfxKoin = Clip("Koin.wav");
        game.sfxKunci = Clip("Kunci.wav");
        game.sfxGempa = Clip("Gempa.wav");
        game.sfxTerluka = Clip("Terluka.wav");
        game.sfxKetahuan = Clip("Ketahuan.wav");

        var story = Ensure<StoryPanel>(game.gameObject);
        story.typingClip = Clip("StoryPanelSound.mp3");
        if (story.typingSource == null)
        {
            story.typingSource = game.gameObject.AddComponent<AudioSource>();
            story.typingSource.playOnAwake = false;
            story.typingSource.volume = 0.5f;
        }
        game.storyPanel = story;

        // Teks lama yang tersimpan di scene diganti dengan teks bawaan skrip.
        var defaults = new GameObject("Sementara").AddComponent<GameManager>();
        game.introLoop0 = defaults.introLoop0;
        game.introLoop1 = defaults.introLoop1;
        game.introLoop2 = defaults.introLoop2;
        game.retryLines = defaults.retryLines;
        game.memories = defaults.memories;
        Object.DestroyImmediate(defaults.gameObject);
        EditorUtility.SetDirty(game);
    }
}
