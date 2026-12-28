using System;
using System.Linq;
using SeventhFloor;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Seluruh antarmuka: HUD, menu jeda, menu utama, dan teks cutscene. Semua ukuran memakai acuan 1920 x 1080.
public static partial class Floor7Setup
{
    const string FontDir = "Assets/Art/Fonts", UiDir = "Assets/Art/UI";
    static readonly Color Bone = new Color(0.9f, 0.87f, 0.81f), Dim = new Color(0.9f, 0.87f, 0.81f, 0.55f), Blood = new Color(0.72f, 0.13f, 0.1f);

    /// <summary>Judul, pesan, dan cerita.</summary>
    static TMP_FontAsset Serif => Font("CormorantGaramond-Medium");
    static TMP_FontAsset SerifItalic => Font("CormorantGaramond-MediumItalic");
    /// <summary>Angka, petunjuk, dan tombol.</summary>
    static TMP_FontAsset Sans => Font("BarlowCondensed-Medium");

    static TMP_FontAsset Font(string file)
    {
        string path = $"{FontDir}/{file} SDF.asset";
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (font != null)
        {
            SoftShadow(font.material);
            return font;
        }
        font = TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>($"{FontDir}/{file}.ttf"), 80, 8,
            GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
        var letters = new string(Enumerable.Range(32, 95).Select(c => (char)c).ToArray()) + "\u2013\u2014\u2018\u2019\u201C\u201D\u2026\u2022\u00D7\u00E9";
        if (!font.TryAddCharacters(letters, out string missing)) Debug.LogWarning($"Floor7: huruf tidak ada di {file}: {missing}");
        font.name = file + " SDF";
        font.material.name = file + " Material";
        font.atlasTexture.name = file + " Atlas";
        SoftShadow(font.material);
        AssetDatabase.CreateAsset(font, path);
        AssetDatabase.AddObjectToAsset(font.material, font);
        AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
        // Statis: huruf sudah lengkap, jadi file font tidak berubah lagi saat dimainkan.
        font.atlasPopulationMode = AtlasPopulationMode.Static;
        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();
        return font;
    }

    /// <summary>Bayangan lembut, bukan garis tepi, supaya huruf tetap bersih dan terbaca di atas dinding terang.</summary>
    static void SoftShadow(Material material)
    {
        material.EnableKeyword("UNDERLAY_ON");
        material.SetColor("_UnderlayColor", new Color(0, 0, 0, 0.6f));
        material.SetFloat("_UnderlayOffsetX", 0.2f);
        material.SetFloat("_UnderlayOffsetY", -0.2f);
        material.SetFloat("_UnderlayDilate", 0f);
        material.SetFloat("_UnderlaySoftness", 0.85f);
        EditorUtility.SetDirty(material);
    }

    static Sprite Icon(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{UiDir}/{name}.png");

    static Image Picture(string name, Transform parent, string sprite, Color color, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var rt = Rect(name, parent, anchor, anchor, Vector2.zero, size);
        rt.pivot = anchor;
        rt.anchoredPosition = position;
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite == null ? null : Icon(sprite);
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static Image Stretch(string name, Transform parent, string sprite, Color color)
    {
        var img = Rect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
        img.sprite = sprite == null ? null : Icon(sprite);
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static TMP_Text Text(string name, Transform parent, TMP_FontAsset font, float size, Color color, Vector2 anchor, Vector2 position, Vector2 box, TextAlignmentOptions align, string content = "", float spacing = 0f)
    {
        var t = Label(name, parent, font, size, anchor, position, box, align);
        t.color = color;
        t.text = content;
        t.characterSpacing = spacing;
        t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    /// <summary>Kotak tombol keyboard kecil.</summary>
    static TMP_Text KeyCap(string name, Transform parent, string key, Vector2 anchor, Vector2 position, float width = 38f)
    {
        var cap = Picture(name, parent, "kotak_tombol", Dim, anchor, position, new Vector2(width, 38));
        cap.type = Image.Type.Sliced;
        cap.pixelsPerUnitMultiplier = 1.6f;
        var t = Text("Tombol", cap.transform, Sans, 23, Bone, Vector2.one * 0.5f, new Vector2(0, 0), new Vector2(width, 38), TextAlignmentOptions.Center, key);
        return t;
    }

    static void ScaleTo1080(GameObject canvas)
    {
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
    }

    static void SetupUI(GameManager game)
    {
        var canvasObject = GameObject.Find("Canvas");
        ScaleTo1080(canvasObject);
        var canvas = canvasObject.transform;
        // Semua isi Canvas dibuat ulang di bawah ini.
        while (canvas.childCount > 0) Object.DestroyImmediate(canvas.GetChild(0).gameObject);

        var hud = Rect("Pesan Permainan", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var flash = Stretch("Layar Merah", hud, null, new Color(0.45f, 0, 0, 0));
        game.hurtFlash = flash.gameObject.AddComponent<ScreenFlash>();
        // Sudut layar digelapkan sedikit supaya ikon terbaca di atas meja atau dinding terang.
        Shade(hud, "Gelap Kiri Bawah", Vector2.zero, new Vector2(900, 420));
        Shade(hud, "Gelap Kanan Atas", Vector2.one, new Vector2(1200, 420));
        Object.FindFirstObjectByType<PauseMenuController>().hud = hud.gameObject.AddComponent<CanvasGroup>();
        SetupDanger(hud);
        SetupMessages(hud);
        SetupStatus(hud, game);
        SetupZone(hud);
        SetupStory(hud, game);
        SetupControls(hud, game);
        SetupPauseMenu(canvas);
        SetupReader(canvas);
    }

    static void SetupDanger(RectTransform hud)
    {
        var red = new Color(0.62f, 0.03f, 0.02f, 0f);
        var edges = hud.gameObject.AddComponent<DangerEdges>();
        edges.left = Stretch("Bahaya Kiri", hud, "gelap_kiri", red);
        edges.left.rectTransform.anchorMax = new Vector2(0.24f, 1);
        edges.right = Stretch("Bahaya Kanan", hud, "gelap_kiri", red);
        edges.right.rectTransform.anchorMin = new Vector2(0.76f, 0);
        edges.right.rectTransform.localScale = new Vector3(-1, 1, 1);
        edges.behind = Stretch("Bahaya Belakang", hud, "gelap_bawah", red);
        edges.behind.rectTransform.anchorMax = new Vector2(1, 0.32f);
    }

    static void Shade(RectTransform hud, string name, Vector2 corner, Vector2 size)
    {
        var shade = Picture(name, hud, "bayangan", new Color(0, 0, 0, 0.85f), corner, Vector2.zero, size);
        // Titik tengah bayangan ada di sudut layar.
        shade.rectTransform.pivot = Vector2.one * 0.5f;
        shade.rectTransform.anchoredPosition = new Vector2(corner.x > 0 ? -180 : 180, corner.y > 0 ? -70 : 70);
    }

    static void SetupMessages(RectTransform hud)
    {
        var ui = hud.gameObject.AddComponent<NotificationUI>();
        var top = new Vector2(0.5f, 1f);
        var message = Rect("Pesan", hud, top, top, new Vector2(0, -150), new Vector2(1640, 90));
        message.pivot = top;
        ui.messageGroup = message.gameObject.AddComponent<CanvasGroup>();
        ui.messageGroup.blocksRaycasts = false;
        var shade = Stretch("Alas", message, "bayangan", new Color(0, 0, 0, 0.55f));
        shade.rectTransform.sizeDelta = new Vector2(0, 60);
        ui.messageText = Text("Tulisan", message, Serif, 44, Bone, Vector2.one * 0.5f, new Vector2(0, 6), new Vector2(1620, 90), TextAlignmentOptions.Center);
        Picture("Garis", message, "garis", new Color(Blood.r, Blood.g, Blood.b, 0.9f), new Vector2(0.5f, 0), new Vector2(0, 2), new Vector2(420, 2));

        // Petunjuk benda: kotak tombol dan tulisannya selalu di tengah bersama-sama.
        var middle = Vector2.one * 0.5f;
        var prompt = Rect("Petunjuk", hud, middle, middle, new Vector2(0, -92), new Vector2(700, 40));
        ui.promptGroup = prompt.gameObject.AddComponent<CanvasGroup>();
        ui.promptGroup.blocksRaycasts = false;
        var under = Stretch("Alas", prompt, "bayangan", new Color(0, 0, 0, 0.7f));
        under.rectTransform.sizeDelta = new Vector2(-120, 70);
        under.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        var row = prompt.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.childAlignment = TextAnchor.MiddleCenter;
        row.spacing = 12;
        row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
        ui.promptKeyText = KeyCap("Kotak", prompt, "E", middle, Vector2.zero);
        ui.promptKey = ui.promptKeyText.transform.parent.gameObject;
        var size = ui.promptKey.AddComponent<LayoutElement>();
        size.preferredWidth = size.preferredHeight = 38;
        ui.promptText = Text("Tulisan", prompt, Sans, 27, Bone, middle, Vector2.zero, new Vector2(500, 38), TextAlignmentOptions.Center, "", 1.5f);
        ui.promptText.textWrappingMode = TextWrappingModes.NoWrap;

        Picture("Titik Bidik", hud, "titik", new Color(1, 1, 1, 0.6f), middle, Vector2.zero, Vector2.one * 9f);

        var corner = Vector2.one;
        Text("Judul Tujuan", hud, Sans, 19, new Color(Blood.r * 1.25f, 0.2f, 0.17f), corner, new Vector2(-56, -44), new Vector2(500, 26), TextAlignmentOptions.TopRight, "TUJUAN", 14f);
        ui.objectiveText = Text("Tujuan", hud, Serif, 32, Bone, corner, new Vector2(-56, -66), new Vector2(620, 44), TextAlignmentOptions.TopRight);
    }

    static void SetupStatus(RectTransform hud, GameManager game)
    {
        var view = hud.gameObject.AddComponent<HudView>();
        game.view = view;
        view.candleLit = Icon("lilin_nyala");
        view.candleOut = Icon("lilin_padam");

        view.keys = Enumerable.Range(0, 3).Select(i =>
            Picture($"Kunci {i + 1}", hud, "kunci", view.faint, Vector2.one, new Vector2(-54 - (2 - i) * 34, -116), Vector2.one * 38f)).ToArray();

        var corner = Vector2.zero;
        view.candles = Enumerable.Range(0, 3).Select(i =>
            Picture($"Nyawa {i + 1}", hud, "lilin_nyala", view.normal, corner, new Vector2(48 + i * 44, 104), Vector2.one * 58f)).ToArray();

        view.torchIcon = Picture("Senter", hud, "senter", view.normal, corner, new Vector2(56, 54), Vector2.one * 38f);
        Picture("Alas Baterai", hud, null, new Color(1, 1, 1, 0.14f), corner, new Vector2(106, 71), new Vector2(96, 4));
        view.torchFill = Picture("Baterai", hud, "putih", view.normal, corner, new Vector2(106, 71), new Vector2(96, 4));
        view.torchFill.type = Image.Type.Filled;
        view.torchFill.fillMethod = Image.FillMethod.Horizontal;
        view.torchText = Text("Persen", hud, Sans, 24, view.normal, corner, new Vector2(212, 58), new Vector2(80, 30), TextAlignmentOptions.Left);

        view.coinIcon = Picture("Koin", hud, "koin", view.gold, corner, new Vector2(292, 55), Vector2.one * 36f);
        view.coinText = Text("Jumlah Koin", hud, Sans, 30, view.normal, corner, new Vector2(338, 56), new Vector2(80, 34), TextAlignmentOptions.Left);
        Object.FindFirstObjectByType<Flashlight>().hud = view;

        // Stamina: satu garis tipis di tengah bawah.
        var line = Rect("StaminaBar", hud, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 58), new Vector2(360, 4));
        Stretch("Alas", line, null, new Color(1, 1, 1, 0.14f));
        var fill = Stretch("Isi", line, null, Bone);
        var bar = line.gameObject.AddComponent<Slider>();
        bar.interactable = false;
        bar.transition = Selectable.Transition.None;
        bar.fillRect = fill.rectTransform;
        line.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
        line.gameObject.AddComponent<StaminaBar>();
        Object.FindFirstObjectByType<PlayerMovement>().staminaBar = bar;
    }

    static void SetupStory(RectTransform hud, GameManager game)
    {
        var bottom = new Vector2(0.5f, 0);
        var panel = Rect("PanelCerita", hud, bottom, bottom, new Vector2(0, 96), new Vector2(1360, 130));
        panel.pivot = bottom;
        Stretch("Alas", panel, "bayangan", new Color(0, 0, 0, 0.72f)).rectTransform.sizeDelta = new Vector2(200, 70);
        var story = Ensure<StoryPanel>(game.gameObject);
        story.panel = panel.gameObject;
        story.text = Text("Tulisan", panel, SerifItalic, 40, Bone, Vector2.one * 0.5f, Vector2.zero, new Vector2(1160, 130), TextAlignmentOptions.Center);
        panel.gameObject.SetActive(false);
    }

    static void SetupControls(RectTransform hud, GameManager game)
    {
        // Jangkarnya di kiri bawah, jadi daftar ini mengecil ke arah ikon lilin.
        var left = Vector2.zero;
        var list = Rect("ControlHUD", hud, left, left, Vector2.zero, new Vector2(380, 340));
        list.pivot = left;
        list.anchoredPosition = new Vector2(52, 192);
        list.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
        var rows = new[]
        {
            ("WASD", "Jalan"), ("Shift", "Lari"), ("E", "Pakai / ambil"), ("F", "Senter"),
            ("G", "Tahan: bidik koin, lepas: lempar"), ("M", "Peta di HP"), ("Esc", "Jeda"),
        };
        for (int i = 0; i < rows.Length; i++)
        {
            float y = -i * 50f;
            KeyCap("Tombol " + rows[i].Item1, list, rows[i].Item1, new Vector2(0, 1), new Vector2(0, y), rows[i].Item1.Length > 1 ? 74f : 38f);
            Text("Guna " + rows[i].Item1, list, Sans, 25, Bone, new Vector2(0, 1), new Vector2(90, y), new Vector2(420, 38), TextAlignmentOptions.Left, rows[i].Item2, 1f);
        }
        game.controlsHUD = list.gameObject.AddComponent<ControlsHint>();
        list.gameObject.SetActive(false);
    }

    /// <summary>Tombol teks rata kiri. Seluruh barisnya bisa diklik.</summary>
    static Button TextButton(string name, Transform parent, string label, Vector2 anchor, Vector2 position, UnityAction onClick, float size = 40f)
    {
        var rt = Rect(name, parent, anchor, anchor, position, new Vector2(460, size * 1.5f));
        rt.pivot = new Vector2(0, 0.5f);
        rt.anchoredPosition = position;
        var area = rt.gameObject.AddComponent<Image>();
        area.color = Color.clear;
        var button = rt.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        if (onClick != null) UnityEventTools.AddPersistentListener(button.onClick, onClick);
        var hover = rt.gameObject.AddComponent<MenuButton>();
        var left = new Vector2(0, 0.5f);
        hover.mark = Picture("Tanda", rt, null, Blood, left, new Vector2(-22, 0), new Vector2(3, size * 0.9f));
        hover.label = Text("Tulisan", rt, Sans, size, hover.normal, left, Vector2.zero, new Vector2(440, size * 1.5f), TextAlignmentOptions.Left, label, 6f);
        return button;
    }

    static Slider LabelledSlider(Transform parent, string label, float y, float min, float max, out TMP_Text value)
    {
        var left = new Vector2(0, 0.5f);
        Text("Nama " + label, parent, Sans, 28, Bone, left, new Vector2(0, y), new Vector2(300, 40), TextAlignmentOptions.Left, label, 3f);
        value = Text("Nilai " + label, parent, Sans, 28, Dim, left, new Vector2(690, y), new Vector2(110, 40), TextAlignmentOptions.Left);
        var rt = Rect(label, parent, left, left, Vector2.zero, new Vector2(360, 34));
        rt.pivot = left;
        rt.anchoredPosition = new Vector2(300, y);
        var hit = rt.gameObject.AddComponent<Image>();
        hit.color = Color.clear;
        Image Line(string name, Transform p, Color c)
        {
            var img = Stretch(name, p, null, c);
            img.rectTransform.anchorMin = new Vector2(0, 0.5f);
            img.rectTransform.anchorMax = new Vector2(1, 0.5f);
            img.rectTransform.sizeDelta = new Vector2(0, 4);
            return img;
        }
        Line("Alas", rt, new Color(1, 1, 1, 0.16f));
        var fill = Line("Isi", rt, Blood);
        var slide = Rect("Geser", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var handle = Rect("Pegangan", slide, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(16, -14)).gameObject.AddComponent<Image>();
        handle.color = Bone;
        var s = rt.gameObject.AddComponent<Slider>();
        s.transition = Selectable.Transition.None;
        s.fillRect = fill.rectTransform;
        s.handleRect = handle.rectTransform;
        s.targetGraphic = handle;
        s.minValue = min;
        s.maxValue = max;
        // Slider mengatur ulang jangkar isinya, jadi tebal garis dikembalikan di sini.
        fill.rectTransform.sizeDelta = new Vector2(0, -30);
        handle.rectTransform.sizeDelta = new Vector2(8, -8);
        return s;
    }

    static GameObject SettingsPage(Transform parent, Vector2 position, UnityAction onBack)
    {
        var left = new Vector2(0, 0.5f);
        var page = Rect("Pengaturan", parent, left, left, Vector2.zero, new Vector2(900, 360));
        page.pivot = left;
        page.anchoredPosition = position;
        var panel = page.gameObject.AddComponent<SettingsPanel>();
        panel.volume = LabelledSlider(page, "VOLUME", 90, 0f, 1f, out panel.volumeText);
        panel.mouse = LabelledSlider(page, "KEPEKAAN MOUSE", 20, 0.2f, 3f, out panel.mouseText);
        TextButton("Kembali", page, "KEMBALI", left, new Vector2(0, -80), onBack, 34f);
        page.gameObject.SetActive(false);
        return page.gameObject;
    }

    static void SetupPauseMenu(Transform canvas)
    {
        var pause = Object.FindFirstObjectByType<PauseMenuController>();
        var root = Rect("PauseMenuContainer", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var options = Rect("PauseOptions", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var notes = Rect("PauseNotes", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        foreach (var page in new[] { root, options, notes })
        {
            Stretch("Gelap", page, null, new Color(0.01f, 0.01f, 0.012f, 0.72f)).raycastTarget = true;
            var side = Stretch("Sisi", page, "gelap_kiri", new Color(0, 0, 0, 0.85f));
            side.rectTransform.anchorMax = new Vector2(0.6f, 1);
        }
        var left = new Vector2(0, 0.5f);
        Text("Judul", root, Serif, 88, Bone, left, new Vector2(150, 230), new Vector2(900, 110), TextAlignmentOptions.Left, "Terjeda");
        TextButton("Btn_Resume", root, "LANJUTKAN", left, new Vector2(156, 90), pause.ResumeGame);
        TextButton("Btn_Restart", root, "ULANGI DARI LIFT", left, new Vector2(156, 20), pause.RestartLevel);
        TextButton("Btn_Notes", root, "CATATAN IBU", left, new Vector2(156, -50), pause.OpenNotes);
        TextButton("Btn_Options", root, "PENGATURAN", left, new Vector2(156, -120), pause.OpenOptions);
        TextButton("Btn_MainMenu", root, "MENU UTAMA", left, new Vector2(156, -190), pause.LoadMainMenu);
        TextButton("Btn_Desktop", root, "KELUAR", left, new Vector2(156, -260), pause.QuitGame);

        Text("Judul", notes, Serif, 88, Bone, left, new Vector2(150, 230), new Vector2(900, 110), TextAlignmentOptions.Left, "Catatan Ibu");
        var list = notes.gameObject.AddComponent<NoteList>();
        list.countText = Text("Jumlah", notes, Sans, 28, Dim, left, new Vector2(156, 150), new Vector2(600, 40), TextAlignmentOptions.Left, "", 1f);
        list.rows = NoteLibrary.Rooms.Select((room, i) => TextButton("Catatan " + room, notes, "", left, new Vector2(156, 80 - i * 56), null, 34f)).ToArray();
        TextButton("Kembali", notes, "KEMBALI", left, new Vector2(156, -350), pause.CloseNotes, 34f);
        Text("Judul", options, Serif, 88, Bone, left, new Vector2(150, 230), new Vector2(900, 110), TextAlignmentOptions.Left, "Pengaturan");
        SettingsPage(options, new Vector2(156, 0), pause.CloseOptions).SetActive(true);
        pause.pauseMenuUI = root.gameObject;
        pause.optionsPanel = options.gameObject;
        pause.notesPanel = notes.gameObject;
        notes.gameObject.SetActive(false);
        root.gameObject.SetActive(false);
        options.gameObject.SetActive(false);
        EditorUtility.SetDirty(pause);
    }

    /// <summary>Kertas catatan ibu di tengah layar, di atas menu jeda sekalipun.</summary>
    static void SetupReader(Transform canvas)
    {
        var middle = Vector2.one * 0.5f;
        var root = Rect("Pembaca Catatan", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var page = Rect("Isi", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Stretch("Gelap", page, null, new Color(0.01f, 0.01f, 0.012f, 0.86f)).raycastTarget = true;
        var reader = root.gameObject.AddComponent<NoteReader>();
        reader.page = page.gameObject.AddComponent<CanvasGroup>();
        var paper = Picture("Kertas", page, "kertas", new Color(0.93f, 0.9f, 0.86f), middle, new Vector2(0, 14), new Vector2(690, 874));
        paper.rectTransform.localRotation = Quaternion.Euler(0, 0, -1.6f);
        reader.paper = paper.rectTransform;
        reader.bodyText = Text("Tulisan", paper.transform, Font("NothingYouCouldDo"), 47, new Color(0.12f, 0.13f, 0.24f), middle, new Vector2(4, 10), new Vector2(540, 660), TextAlignmentOptions.Left);
        reader.bodyText.lineSpacing = 14f;
        // Bayangan huruf bawaan membuat tinta tampak kotor di kertas terang.
        reader.bodyText.fontSharedMaterial.DisableKeyword("UNDERLAY_ON");
        reader.placeText = Text("Tempat", page, SerifItalic, 34, Dim, new Vector2(0.5f, 0), new Vector2(0, 58), new Vector2(700, 44), TextAlignmentOptions.Center);
        reader.countText = Text("Jumlah", page, Sans, 26, Dim, new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(700, 34), TextAlignmentOptions.Center, "", 1f);
        KeyCap("Kotak", page, "E", new Vector2(1, 0), new Vector2(-150, 44));
        Text("Simpan", page, Sans, 27, Bone, new Vector2(1, 0), new Vector2(-46, 44), new Vector2(96, 38), TextAlignmentOptions.Right, "Simpan", 1f);
        reader.source = Object.FindFirstObjectByType<GameManager>().sfxSource;
        reader.paperClip = Clip("Kertas.wav");
        page.gameObject.SetActive(false);
    }

    /// <summary>Menu utama dan teks cutscene memakai huruf yang sama dengan permainan.</summary>
    [MenuItem("Floor7/5. Siapkan Menu dan Cutscene")]
    public static void SetupMenus()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenuScene.unity", OpenSceneMode.Single);
        var canvasObject = GameObject.Find("Canvas");
        ScaleTo1080(canvasObject);
        var canvas = canvasObject.transform;
        foreach (var t in canvas.Cast<Transform>().Where(t => t.name != "MainMenuBackground").ToList()) Object.DestroyImmediate(t.gameObject);

        // Latar memenuhi layar tanpa menjadi gepeng.
        var background = canvas.Find("MainMenuBackground").GetComponent<Image>();
        var fit = Ensure<AspectRatioFitter>(background.gameObject);
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = background.sprite.rect.width / background.sprite.rect.height;

        var side = Stretch("Sisi Gelap", canvas, "gelap_kiri", new Color(0, 0, 0, 0.92f));
        side.rectTransform.anchorMax = new Vector2(0.72f, 1);
        var foot = Stretch("Bawah Gelap", canvas, "gelap_bawah", new Color(0, 0, 0, 0.6f));
        foot.rectTransform.anchorMax = new Vector2(1, 0.4f);

        var left = new Vector2(0, 0.5f);
        var title = Text("Judul", canvas, Serif, 148, Bone, left, new Vector2(144, 190), new Vector2(1200, 180), TextAlignmentOptions.Left, "The 7th Floor", -1f);
        title.textWrappingMode = TextWrappingModes.NoWrap;
        Picture("Garis Judul", canvas, null, Blood, left, new Vector2(156, 98), new Vector2(64, 3));
        Text("Anak Judul", canvas, Sans, 36, new Color(0.85f, 0.24f, 0.19f), left, new Vector2(240, 98), new Vector2(600, 50), TextAlignmentOptions.Left, "KARMA", 46f);

        var manager = Object.FindFirstObjectByType<MainMenuManager>();
        var menu = Rect("Menu", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        TextButton("PlayButton", menu, "MULAI", left, new Vector2(156, -60), manager.MainkanGame, 44f);
        TextButton("SettingsButton", menu, "PENGATURAN", left, new Vector2(156, -136), manager.BukaSettings, 44f);
        TextButton("ExitButton", menu, "KELUAR", left, new Vector2(156, -212), manager.KeluarGame, 44f);
        manager.panelMenu = menu.gameObject;
        manager.panelSettings = SettingsPage(canvas, new Vector2(156, -130), manager.KembaliKeMenu);

        var pick = Rect("Kesulitan", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Text("Pilih", pick, Sans, 30, Dim, left, new Vector2(156, 22), new Vector2(700, 40), TextAlignmentOptions.Left, "PILIH KESULITAN", 8f);
        void Option(string name, Difficulty difficulty, float y, UnityAction act)
        {
            var rules = DifficultyRules.For(difficulty);
            TextButton(name, pick, rules.Name, left, new Vector2(156, y), act, 44f);
            Text("Keterangan " + name, pick, Sans, 26, Dim, left, new Vector2(156, y - 42), new Vector2(900, 34), TextAlignmentOptions.Left, rules.Blurb, 1f);
        }
        Option("EasyButton", Difficulty.Easy, -50, manager.Mudah);
        Option("MediumButton", Difficulty.Medium, -152, manager.Sedang);
        Option("HardButton", Difficulty.Hard, -254, manager.Sulit);
        TextButton("Kembali", pick, "KEMBALI", left, new Vector2(156, -362), manager.KembaliKeMenu, 34f);
        manager.panelKesulitan = pick.gameObject;
        manager.tandaDeveloper = Text("Tanda Developer", pick, Sans, 26, new Color(1f, 0.78f, 0.3f), left, new Vector2(520, 22), new Vector2(600, 34), TextAlignmentOptions.Left, "MODE DEVELOPER: tanpa cutscene, F1 membuka panel", 1f).gameObject;
        pick.gameObject.SetActive(false);

        var developer = TextButton("DeveloperButton", menu, "DEVELOPER", new Vector2(1, 0), new Vector2(-210, 58), manager.ModeDeveloper, 24f);
        ((RectTransform)developer.transform).sizeDelta = new Vector2(190, 40);
        manager.tombolDeveloper = developer.gameObject;
        Text("Saran", canvas, Sans, 22, new Color(Bone.r, Bone.g, Bone.b, 0.4f), Vector2.zero, new Vector2(156, 48), new Vector2(700, 30), TextAlignmentOptions.BottomLeft, "Lebih seram dengan headphone", 2f);
        EditorUtility.SetDirty(manager);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        foreach (var name in new[] { "IntroCutscene", "OutroCutscene" })
        {
            scene = EditorSceneManager.OpenScene($"Assets/Scenes/{name}.unity", OpenSceneMode.Single);
            foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                t.font = SerifItalic;
                t.fontSharedMaterial = SerifItalic.material;
                t.fontSize = 54;
                t.enableAutoSizing = false;
                t.fontStyle = FontStyles.Normal;
                t.color = Bone;
                t.text = "";
                t.alignment = TextAlignmentOptions.Center;
                t.rectTransform.sizeDelta = new Vector2(1300, 220);
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                EditorUtility.SetDirty(t);
            }
            SetupSkip();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        Debug.Log("Floor7: menu dan cutscene siap.");
    }

    /// <summary>Petunjuk "Spasi: Lewati" di pojok kanan bawah, di atas layar hitam sekalipun.</summary>
    static void SetupSkip()
    {
        const string name = "Lewati Cutscene";
        var old = GameObject.Find(name);
        if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        ScaleTo1080(root);
        var corner = new Vector2(1, 0);
        var shade = Picture("Alas", root.transform, "bayangan", new Color(0, 0, 0, 0.8f), corner, Vector2.zero, new Vector2(620, 260));
        shade.rectTransform.pivot = Vector2.one * 0.5f;
        shade.rectTransform.anchoredPosition = new Vector2(-150, 66);
        KeyCap("Kotak", root.transform, "Spasi", corner, new Vector2(-146, 48), 84f);
        Text("Tulisan", root.transform, Sans, 27, Bone, corner, new Vector2(-56, 48), new Vector2(80, 38), TextAlignmentOptions.Right, "Lewati", 1f);

        var skip = root.AddComponent<CutsceneSkip>();
        skip.hint = root.GetComponent<CanvasGroup>();
        var intro = Object.FindFirstObjectByType<CutsceneManager>();
        var outro = Object.FindFirstObjectByType<OutroLoopManager>();
        UnityEventTools.AddPersistentListener(skip.onSkip, intro != null ? intro.Lewati : (UnityAction)outro.Lewati);
    }

    /// <summary>Logam mengilap tampak hitam di ruangan gelap, jadi koin karma sedikit berpendar sendiri.</summary>
    static void ShineCoin(Transform root)
    {
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
        {
            var source = r.sharedMaterial;
            string path = $"{MaterialDir}/Koin Berpendar.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(source);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            mat.SetTexture("_EmissionMap", mat.GetTexture("_BaseMap"));
            mat.SetColor("_EmissionColor", new Color(1f, 0.74f, 0.34f) * 0.45f);
            EditorUtility.SetDirty(mat);
            r.sharedMaterial = mat;
        }
    }

    /// <summary>Bidikan koin: garis lintasan, tanda jatuh, dan koin di tangan.</summary>
    static void SetupThrower(GameObject player, Camera cam)
    {
        foreach (var old in new[] { "Bidikan Koin" })
            if (player.transform.Find(old) != null) Object.DestroyImmediate(player.transform.Find(old).gameObject);
        if (cam.transform.Find("Koin di Tangan") != null) Object.DestroyImmediate(cam.transform.Find("Koin di Tangan").gameObject);

        var thrower = Ensure<CoinThrower>(player);
        thrower.view = cam.transform;
        thrower.speed = 12.5f;
        thrower.lift = 2.2f;
        thrower.coinPrefab = AssetDatabase.LoadAssetAtPath<ThrownCoin>($"{PrefabDir}/Koin Lempar.prefab");
        var aim = Group(player.transform, "Bidikan Koin");
        var arc = Group(aim, "Lintasan").gameObject.AddComponent<LineRenderer>();
        arc.useWorldSpace = true;
        arc.widthCurve = new AnimationCurve(new Keyframe(0, 0.004f), new Keyframe(1, 0.022f));
        arc.colorGradient = Fade(new Color(1f, 0.82f, 0.45f), 0.05f, 0.75f);
        arc.sharedMaterial = Glowing("Cahaya Koin", null, Color.white);
        arc.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        arc.receiveShadows = false;
        arc.enabled = false;
        thrower.arc = arc;
        thrower.marker = Ring(aim, "Tanda Jatuh", new Color(1f, 0.8f, 0.45f, 0.85f)).transform;
        thrower.marker.gameObject.SetActive(false);

        var hand = Group(cam.transform, "Koin di Tangan", new Vector3(0.17f, -0.125f, 0.42f));
        Visual(hand, CoinModel, 0.05f);
        ShineCoin(hand);
        foreach (var r in hand.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        hand.gameObject.SetActive(false);
        thrower.held = hand;
        thrower.throwClip = Clip("KoinLempar.wav");
        thrower.source = Ensure<AudioSource>(aim.gameObject);
        thrower.source.playOnAwake = false;
        EditorUtility.SetDirty(thrower);
    }
}
