using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Kamera yang menggambar tiap benda dengan nomornya sebagai warna. Dua permukaan yang berhimpitan bergantian
/// menutupi satu sama lain saat kamera bergeser sedikit saja, dan di sini pergantian itu bisa dihitung.
/// </summary>
public sealed class LayarBernomor : IDisposable
{
    public const int W = 960, H = 540;
    public static readonly Vector3 Geser = new Vector3(0.0002f, 0.0001f, 0.0002f);

    const string Penanda = @"Shader ""Hidden/Penanda"" { Properties { _Nomor (""Nomor"", Float) = 0 } SubShader { Pass { Cull Back ZWrite On
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include ""UnityCG.cginc""
        float _Nomor;
        float4 vert(float4 p : POSITION) : SV_POSITION { return UnityObjectToClipPos(p); }
        float4 frag() : SV_Target { return float4(fmod(_Nomor, 256) / 255, floor(_Nomor / 256) / 255, 0, 1); }
        ENDHLSL } } }";

    public readonly Camera Cam;
    public readonly Renderer[] Benda;
    public readonly Texture2D Gambar = new Texture2D(W, H, TextureFormat.RGBA32, false, true);
    readonly RenderTexture layar = new RenderTexture(W, H, 32, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
    readonly Material[][] asli, samaran;
    readonly bool[] beda = new bool[W * H];

    public LayarBernomor(int lapisan, float near, float far, float fov, bool termasukTersembunyi = false)
    {
        Cam = new GameObject("Kamera Bernomor").AddComponent<Camera>();
        Cam.nearClipPlane = near; Cam.farClipPlane = far; Cam.fieldOfView = fov; Cam.cullingMask = lapisan;
        Cam.clearFlags = CameraClearFlags.SolidColor; Cam.backgroundColor = Color.black; Cam.enabled = false; Cam.allowHDR = false;
        Benda = Object.FindObjectsByType<Renderer>(termasukTersembunyi ? FindObjectsInactive.Include : FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(r => (r is MeshRenderer || r is SkinnedMeshRenderer) && r.enabled && (lapisan & 1 << r.gameObject.layer) != 0).ToArray();
        asli = Benda.Select(r => r.sharedMaterials).ToArray();
        Shader polos = null;
#if UNITY_EDITOR
        polos = UnityEditor.ShaderUtil.CreateShaderAsset(Penanda, false);
#endif
        samaran = Benda.Select((r, i) =>
        {
            var m = new Material(polos);
            m.SetFloat("_Nomor", i + 1);
            return Enumerable.Repeat(m, asli[i].Length).ToArray();
        }).ToArray();
    }

    /// <summary>Memakai warna nomor atau warna asli.</summary>
    public void Bernomor(bool ya)
    {
        for (int i = 0; i < Benda.Length; i++) if (Benda[i] != null) Benda[i].sharedMaterials = ya ? samaran[i] : asli[i];
    }

    public Color32[] Potret(Vector3 mata, Quaternion arah, bool digeser)
    {
        Cam.transform.SetPositionAndRotation(digeser ? mata + arah * Geser : mata, arah);
        Cam.targetTexture = layar;
        Cam.Render();
        RenderTexture.active = layar;
        Gambar.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        RenderTexture.active = null;
        return Gambar.GetPixels32();
    }

    /// <summary>Nomor benda di piksel itu, mulai dari 0; -1 bila kosong.</summary>
    public int Nomor(Color32 c) { int n = (c.r | c.g << 8) - 1; return n < Benda.Length ? n : -1; }

    /// <summary>Piksel di dalam bidang yang berubah. Tepi benda selalu berubah satu piksel, jadi tidak dihitung.</summary>
    public IEnumerable<int> Berubah(Color32[] a, Color32[] b, int ambang = 0)
    {
        for (int i = 0; i < beda.Length; i++) beda[i] = Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b) > ambang;
        for (int y = 1; y < H - 1; y++)
            for (int x = 1; x < W - 1; x++)
            {
                int i = y * W + x, n = 0;
                if (!beda[i]) continue;
                for (int dy = -W; dy <= W; dy += W) for (int dx = -1; dx <= 1; dx++) if (beda[i + dy + dx]) n++;
                if (n >= 5) yield return i;
            }
    }

    public static string Nama(Transform t)
    {
        var s = t.name;
        for (var p = t.parent; p != null; p = p.parent) if (p.name != "Putar" && p.name != "Isi Lantai") s = p.name.Replace("(Clone)", "") + "/" + s;
        return s;
    }

    public void Dispose()
    {
        Bernomor(false);
        Cam.targetTexture = null;
        layar.Release();
        Object.DestroyImmediate(Cam.gameObject);
        foreach (var m in samaran) if (m.Length > 0) Object.DestroyImmediate(m[0]);
    }
}
