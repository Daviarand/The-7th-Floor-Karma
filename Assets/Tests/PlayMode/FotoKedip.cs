using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SeventhFloor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Bukan tes: berkeliling seluruh lantai untuk mencari permukaan yang berkedip, dengan perabot tertutup lalu terbuka.
/// Laporannya di Library/Floor7Preview/kedip-*.txt. Jalankan manual lewat filter.
/// </summary>
[Explicit]
public class FotoKedip
{
    const string Dir = "Library/Floor7Preview";

    class Temuan { public int Jumlah, Terbanyak; public Vector3 Mata; public Quaternion Arah; public Rect Kotak; }

    static void Catat(Dictionary<string, Temuan> ke, Dictionary<string, List<int>> isi, Vector3 mata, Quaternion arah)
    {
        const int W = LayarBernomor.W;
        foreach (var k in isi)
        {
            if (k.Value.Count < 12) continue;
            if (!ke.TryGetValue(k.Key, out var t)) ke[k.Key] = t = new Temuan();
            t.Jumlah += k.Value.Count;
            if (k.Value.Count <= t.Terbanyak) continue;
            t.Terbanyak = k.Value.Count; t.Mata = mata; t.Arah = arah;
            t.Kotak = Rect.MinMaxRect(k.Value.Min(i => i % W), k.Value.Min(i => i / W), k.Value.Max(i => i % W), k.Value.Max(i => i / W));
        }
    }

    /// <summary>Sama, tetapi dari kamera cutscene di sepanjang adegannya.</summary>
    [UnityTest, Timeout(300000)]
    public IEnumerator Adegan([Values("IntroCutscene", "OutroCutscene", "EndingScene")] string scene)
    {
        RunSession.NewGame(3);
        if (scene != "IntroCutscene") RunSession.Retry(escaped: true);
        AudioListener.volume = 0f;
        yield return SceneManager.LoadSceneAsync(scene);
        yield return null;
        var hasil = new Dictionary<string, Temuan>();
        var main = Camera.main;
        int n = 0;
        Time.timeScale = 4f;
        for (float berikut = 0f, mulai = Time.realtimeSinceStartup; Time.realtimeSinceStartup - mulai < 25f && CutsceneDirector.Current != null && !CutsceneDirector.Current.Leaving; )
        {
            if (Time.time >= berikut)
            {
                berikut = Time.time + 1f;
                n++;
                // Benda muncul dan hilang di tengah adegan, jadi nomornya dibuat ulang tiap kali.
                using var layar = new LayarBernomor(main.cullingMask, main.nearClipPlane, main.farClipPlane, main.fieldOfView);
                layar.Bernomor(true);
                var mata = main.transform.position; var arah = main.transform.rotation;
                var a = layar.Potret(mata, arah, false);
                var b = layar.Potret(mata, arah, true);
                var isi = new Dictionary<string, List<int>>();
                foreach (int i in layar.Berubah(a, b))
                {
                    int p = layar.Nomor(a[i]), q = layar.Nomor(b[i]);
                    if (p < 0 || q < 0 || p == q) continue;
                    var kunci = LayarBernomor.Nama(layar.Benda[Mathf.Min(p, q)].transform) + "  X  " + LayarBernomor.Nama(layar.Benda[Mathf.Max(p, q)].transform);
                    if (!isi.TryGetValue(kunci, out var l)) isi[kunci] = l = new List<int>();
                    l.Add(i);
                }
                Catat(hasil, isi, mata, arah);
            }
            yield return null;
        }
        Time.timeScale = 1f;
        Directory.CreateDirectory(Dir);
        File.WriteAllLines($"{Dir}/kedip-{scene}-laporan.txt", hasil.OrderByDescending(t => t.Value.Jumlah).Take(20)
            .Select(t => $"{t.Value.Jumlah,7} {t.Value.Terbanyak,6}  {t.Key}  @ {t.Value.Mata:F2} kotak {t.Value.Kotak}").Prepend($"{n} titik"));
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator Cari([Values(3, 11)] int seed)
    {
        const int W = LayarBernomor.W, H = LayarBernomor.H;
        Directory.CreateDirectory(Dir);
        foreach (var lama in Directory.GetFiles(Dir, $"kedip-{seed}-*")) File.Delete(lama);
        RunSession.NewGame(seed);
        // Putaran akhir membawa puing dan rantai.
        if (seed != 3) for (int i = 0; i < 2; i++) RunSession.Retry(escaped: true);
        Time.timeScale = 6f;
        yield return SceneManager.LoadSceneAsync("MainScene");
        yield return new WaitForSeconds(9f);
        AngelAI.Instance.StopHunt();
        var lantai = FloorBuilder.Instance;
        yield return null;
        Time.timeScale = 0f;
        yield return null;
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
        RenderSettings.fog = false;
        var main = Camera.main;
        using var layar = new LayarBernomor(main.cullingMask, main.nearClipPlane, main.farClipPlane, main.fieldOfView);
        var terang = layar.Cam.gameObject.AddComponent<Light>();
        terang.type = LightType.Point; terang.range = 14f; terang.intensity = 3f;

        var pandangan = new List<(Vector3, Quaternion)>();
        for (int x = 0; x < FloorLayout.Size; x++)
            for (int y = 0; y < FloorLayout.Size; y++)
            {
                var p = lantai.NearestWalkable(lantai.transform.TransformPoint(lantai.Layout.CellCenter(new Vector2Int(x, y))));
                for (int k = 0; k < 3; k++) pandangan.Add((p + Vector3.up * 1.68f, Quaternion.Euler(k == 1 ? 12 : 32, k * 120f + (x + y) % 2 * 60f, 0)));
            }
        int tutup = pandangan.Count;
        foreach (var f in lantai.Furniture)
        {
            var mata = lantai.NearestWalkable(f.Aim + f.front.forward * 0.9f) + Vector3.up * 1.68f;
            pandangan.Add((mata, Quaternion.LookRotation(f.Aim - mata)));
        }
        var berebut = new Dictionary<string, Temuan>();
        var gemerlap = new Dictionary<string, Temuan>();
        for (int no = 0; no < pandangan.Count; no++)
        {
            if (no == tutup)
            {
                Time.timeScale = 1f;
                foreach (var f in lantai.Furniture) if (!f.IsOpen) f.Interact();
                yield return new WaitForSeconds(1.5f);
                Time.timeScale = 0f;
            }
            var (mata, arah) = pandangan[no];
            var asli1 = layar.Potret(mata, arah, false);
            var asli2 = layar.Potret(mata, arah, true);
            layar.Bernomor(true);
            var a = layar.Potret(mata, arah, false);
            var b = layar.Potret(mata, arah, true);
            layar.Bernomor(false);

            void Kumpulkan(Dictionary<string, Temuan> ke, IEnumerable<int> piksel, bool bendaSama)
            {
                var isi = new Dictionary<string, List<int>>();
                foreach (int i in piksel)
                {
                    int p = layar.Nomor(a[i]), q = layar.Nomor(b[i]);
                    if (p < 0 || q < 0 || p == q != bendaSama) continue;
                    var kunci = LayarBernomor.Nama(layar.Benda[Mathf.Min(p, q)].transform) + (p == q ? "" : "  X  " + LayarBernomor.Nama(layar.Benda[Mathf.Max(p, q)].transform));
                    if (!isi.TryGetValue(kunci, out var l)) isi[kunci] = l = new List<int>();
                    l.Add(i);
                }
                Catat(ke, isi, mata, arah);
            }
            Kumpulkan(berebut, layar.Berubah(a, b), false);
            Kumpulkan(gemerlap, layar.Berubah(asli1, asli2, 60), true);
            if (no % 60 == 59) yield return null;
        }
        var laporan = new List<string>();
        foreach (var (judul, hasil) in new[] { ("berebut", berebut), ("gemerlap", gemerlap) })
        {
            int n = 0;
            foreach (var t in hasil.Where(t => t.Value.Jumlah >= 60).OrderByDescending(t => t.Value.Jumlah).Take(24))
            {
                laporan.Add($"{judul} {n:00} {t.Value.Jumlah,7} {t.Value.Terbanyak,6}  {t.Key}  @ {t.Value.Mata:F1} kotak {t.Value.Kotak}");
                for (int k = 0; k < 2; k++)
                {
                    layar.Potret(t.Value.Mata, t.Value.Arah, k == 1);
                    var r = t.Value.Kotak;
                    int s = Mathf.Clamp((int)Mathf.Max(r.width, r.height) + 60, 120, H);
                    int ox = Mathf.Clamp((int)r.center.x - s / 2, 0, W - s), oy = Mathf.Clamp((int)r.center.y - s / 2, 0, H - s);
                    var potong = new Texture2D(s, s, TextureFormat.RGB24, false);
                    potong.SetPixels(layar.Gambar.GetPixels(ox, oy, s, s));
                    File.WriteAllBytes($"{Dir}/kedip-{seed}-{judul}-{n:00}-{k}.png", potong.EncodeToPNG());
                }
                n++;
            }
        }
        File.WriteAllLines($"{Dir}/kedip-{seed}-laporan.txt", laporan);
        Time.timeScale = 1f;
    }
}
