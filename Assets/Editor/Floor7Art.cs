using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Aturan impor dan material untuk aset di Assets/Art.</summary>
public class Floor7Art : AssetPostprocessor
{
    public const string Root = "Assets/Art";
    public const string PrefabDir = Root + "/Prefabs";
    public const string MaterialDir = Root + "/Materials";

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Root)) return;
        var t = (TextureImporter)assetImporter;
        string name = Path.GetFileNameWithoutExtension(assetPath);
        if (assetPath.StartsWith(Root + "/UI/"))
        {
            t.textureType = TextureImporterType.Sprite;
            t.spriteImportMode = SpriteImportMode.Single;
            t.alphaIsTransparency = true;
            t.mipmapEnabled = name != "garis" && name != "putih";
            t.wrapMode = TextureWrapMode.Clamp;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            if (name == "kotak_tombol") t.spriteBorder = Vector4.one * 40;
            return;
        }
        if (name.EndsWith("normal")) t.textureType = TextureImporterType.NormalMap;
        else if (name.EndsWith("mask") || name.EndsWith("noise")) t.sRGBTexture = false;
        t.maxTextureSize = assetPath.Contains("/Surfaces/") || assetPath.Contains("/Angel/") ? 2048 : 1024;
        t.anisoLevel = 4;
        t.wrapMode = TextureWrapMode.Repeat;
    }

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Root)) return;
        var m = (ModelImporter)assetImporter;
        m.importAnimation = false;
        // Hanya Ibu yang bertulang: ia bernapas, terisak, dan menoleh.
        m.animationType = assetPath.StartsWith(Root + "/Ibu/") ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
        m.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
        m.importCameras = m.importLights = false;
        m.importTangents = ModelImporterTangents.CalculateMikk;
        m.isReadable = false;
    }

    static Texture2D Tex(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path);

    static Material Curse(string path, string color, string normal, string mask)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            mat = new Material(Shader.Find("Floor7/Kutukan"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = Shader.Find("Floor7/Kutukan");
        mat.enableInstancing = true;
        mat.SetTexture("_BaseMap", Tex(color));
        mat.SetTexture("_BumpMap", Tex(normal));
        mat.SetTexture("_MaskMap", Tex(mask));
        mat.SetFloat("_Metallic", 1f);
        mat.SetTexture("_CurseNoise", Tex($"{Root}/Surfaces/kutukan_noise.png"));
        SetStone(mat, "rough_plasterbrick_05", new Color(0.62f, 0.64f, 0.66f), 0.5f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    public static void SetStone(Material mat, string surface, Color tint, float tiling)
    {
        mat.SetTexture("_StoneMap", Tex($"{Root}/Surfaces/{surface}/warna.jpg"));
        mat.SetTexture("_StoneBump", Tex($"{Root}/Surfaces/{surface}/normal.jpg"));
        mat.SetTexture("_StoneMask", Tex($"{Root}/Surfaces/{surface}/mask.jpg"));
        mat.SetColor("_StoneTint", tint);
        mat.SetFloat("_StoneTiling", tiling);
    }

    /// <summary>Material permukaan. meter = lebar satu ulangan tekstur; world untuk bangunan yang diam.</summary>
    public static Material Surface(string name, string surface, Color tint, float meter, bool world, string stone = null, float roughness = 1f)
    {
        string dir = $"{Root}/Surfaces/{surface}";
        var mat = Curse($"{MaterialDir}/{name}.mat", dir + "/warna.jpg", dir + "/normal.jpg", dir + "/mask.jpg");
        mat.SetColor("_BaseColor", tint);
        mat.SetFloat("_Tiling", 1f / meter);
        mat.SetFloat("_Roughness", roughness);
        mat.SetFloat("_WorldUV", world ? 1 : 0);
        if (world) mat.EnableKeyword("_WORLD_UV"); else mat.DisableKeyword("_WORLD_UV");
        if (stone != null) SetStone(mat, stone, stone.StartsWith("cobble") ? new Color(0.45f, 0.46f, 0.48f) : new Color(0.62f, 0.62f, 0.63f), stone.StartsWith("cobble") ? 0.45f : 0.4f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    /// <summary>Batu Angel. Ia sudah menjadi batu, jadi kutukan tidak mengubahnya lagi.</summary>
    public static Material AngelStone(string part)
    {
        string dir = $"{Root}/Angel/{part}";
        var mat = Curse($"{MaterialDir}/Angel{char.ToUpper(part[0])}{part.Substring(1)}.mat", dir + "_warna.jpg", dir + "_normal.jpg", dir + "_mask.jpg");
        mat.SetFloat("_CurseMax", 0f);
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_BumpScale", 1.2f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    public static Material Glass(string path)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetFloat("_Surface", 1);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.SetFloat("_SrcBlend", 5); mat.SetFloat("_DstBlend", 10); mat.SetFloat("_ZWrite", 0);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = 3000;
        mat.SetColor("_BaseColor", new Color(0.6f, 0.65f, 0.65f, 0.14f));
        mat.SetFloat("_Smoothness", 0.9f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    /// <summary>Prefab tampilan dari model unduhan, tanpa collider.</summary>
    public static GameObject Model(string id)
    {
        string path = $"{PrefabDir}/{id}.prefab", dir = $"{Root}/Models/{id}";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;
        var source = AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/{id}.fbx");
        if (source == null) { Debug.LogError($"Floor7: model {id} tidak ditemukan"); return null; }
        var groups = Directory.GetFiles(dir, "*_warna.jpg").Select(f => Path.GetFileName(f).Replace("_warna.jpg", "")).OrderByDescending(g => g.Length).ToList();
        var made = new Dictionary<string, Material>();
        Material For(string slot)
        {
            slot = slot.ToLowerInvariant();
            // Nama kelompok paling panjang yang cocok, misalnya bagian "_glass" atau "_artwork".
            string g = groups.FirstOrDefault(x => slot.Contains(x.ToLowerInvariant())) ?? groups.Last();
            if (slot.Contains("glass")) return Glass($"{MaterialDir}/Kaca.mat");
            if (!made.TryGetValue(g, out var mat))
                made[g] = mat = Curse($"{MaterialDir}/Model/{g}.mat", $"{dir}/{g}_warna.jpg", $"{dir}/{g}_normal.jpg", $"{dir}/{g}_mask.jpg");
            return mat;
        }
        var root = new GameObject(id);
        var go = (GameObject)Object.Instantiate(source, root.transform);
        go.name = "Model";
        foreach (var r in go.GetComponentsInChildren<Renderer>())
            r.sharedMaterials = r.sharedMaterials.Select(m => For(m != null ? m.name : "")).ToArray();
        Directory.CreateDirectory(PrefabDir);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    /// <summary>Model buatan Blender. Slot materialnya dicocokkan lewat nama.</summary>
    public static GameObject Custom(string file, string part, Transform parent, System.Func<string, Material> materials)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Custom/{file}.fbx");
        var node = source.GetComponentsInChildren<MeshFilter>().First(f => part == null || f.name == part || f.sharedMesh.name == part);
        var go = new GameObject(part ?? file);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = node.sharedMesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = node.GetComponent<Renderer>().sharedMaterials.Select(m => materials(m.name)).ToArray();
        return go;
    }

    public static IEnumerable<string> AllModels() => Directory.GetDirectories($"{Root}/Models").Select(Path.GetFileName).OrderBy(x => x);

    /// <summary>Membuat semua prefab model lalu memotretnya untuk diperiksa.</summary>
    public static void Import()
    {
        AssetDatabase.Refresh();
        AssetDatabase.DeleteAsset(PrefabDir);
        var ids = AllModels().ToList();
        var stage = new GameObject("Pameran").transform;
        var report = new List<string>();
        for (int i = 0; i < ids.Count; i++)
        {
            var p = Model(ids[i]);
            if (p == null) continue;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(p, stage);
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            report.Add($"Floor7 {ids[i]} {b.size.x:F2} {b.size.y:F2} {b.size.z:F2} bahan {string.Join(",", rs.SelectMany(r => r.sharedMaterials).Select(m => m.name).Distinct())}");
            var wrap = new GameObject("w").transform;
            wrap.SetParent(stage);
            go.transform.SetParent(wrap, false);
            go.transform.localPosition = -b.center;
            wrap.localScale = Vector3.one / Mathf.Max(b.size.x, b.size.y, b.size.z);
            wrap.position = new Vector3(i % 14 * 1.25f, -(i / 14) * 1.25f, 0);
            wrap.rotation = Quaternion.Euler(-14, 205, 0);
        }
        AssetDatabase.SaveAssets();
        foreach (var l in report) Debug.Log(l);
        Photograph("model", new Vector3(8.1f, -5.6f, -10), 6.4f, 2200, 1600);
        Object.DestroyImmediate(stage.gameObject);
    }

    public static void Photograph(string file, Vector3 position, float size, int w, int h)
    {
        var sun = new GameObject("Matahari").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.6f;
        sun.transform.rotation = Quaternion.Euler(35, 25, 0);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = Color.white * 0.45f;
        var cam = new GameObject("Kamera").AddComponent<Camera>();
        cam.transform.position = position;
        cam.orthographic = true;
        cam.orthographicSize = size;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.2f, 0.22f, 0.25f);
        var rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        Directory.CreateDirectory("Library/Floor7Preview");
        File.WriteAllBytes($"Library/Floor7Preview/{file}.png", tex.EncodeToPNG());
        RenderTexture.active = null;
        Object.DestroyImmediate(cam.gameObject);
        Object.DestroyImmediate(sun.gameObject);
    }
}
