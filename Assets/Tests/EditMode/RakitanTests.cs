using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SeventhFloor;
using UnityEditor;
using UnityEngine;

/// <summary>Prefab ruangan dan set: tidak ada benda yang melayang, juga setelah perabotnya dibuka.</summary>
public class RakitanTests
{
    const string Folder = "Assets/Prefabs/Floor7";

    Transform root;
    BoxCollider lantai;

    static IEnumerable<string> Prefab() => Directory.GetFiles(Folder, "*.prefab").Select(Path.GetFileNameWithoutExtension)
        .Where(n => n.StartsWith("Ruang ") || n.StartsWith("Set "));

    void Pasang(string nama)
    {
        root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{nama}.prefab")).transform;
        root.position = Vector3.zero;
    }

    [TearDown]
    public void Bersihkan()
    {
        if (root != null) Object.DestroyImmediate(root.gameObject);
        if (lantai != null) Object.DestroyImmediate(lantai.gameObject);
    }

    static IEnumerable<MeshFilter> Badan(Transform t) => t.GetComponentsInChildren<MeshFilter>().Where(m => m.sharedMesh != null && m.GetComponent<MeshRenderer>() != null);

    static Bounds Kotak(IEnumerable<Vector3> titik)
    {
        var b = new Bounds(titik.First(), Vector3.zero);
        foreach (var p in titik) b.Encapsulate(p);
        return b;
    }

    /// <summary>Rata-rata permukaannya, supaya gagang panjang tidak dianggap seberat kepalanya.</summary>
    static Vector3 TitikBerat(Transform benda)
    {
        var jumlah = Vector3.zero;
        float luas = 0;
        foreach (var m in Badan(benda))
        {
            var v = m.sharedMesh.vertices.Select(m.transform.TransformPoint).ToArray();
            var t = m.sharedMesh.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                float a = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).magnitude;
                jumlah += (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) * (a / 3f);
                luas += a;
            }
        }
        return jumlah / luas;
    }

    /// <summary>Yang digantung di dinding ditandai di namanya.</summary>
    static bool DiDinding(Transform benda) => benda.name.EndsWith("(gantung)") || benda.name == "Lembaran" || benda.name == "Layar TV" || benda.name == "Paku";

    [Test]
    public void SemuaBendaBertumpu()
    {
        var salah = new List<string>();
        int diperiksa = 0;
        foreach (var nama in Prefab())
        {
            Pasang(nama);
            foreach (var c in root.GetComponentsInChildren<Collider>()) c.enabled = false;
            foreach (var m in Badan(root)) m.gameObject.AddComponent<MeshCollider>().sharedMesh = m.sharedMesh;
            lantai = new GameObject("Lantai Uji").AddComponent<BoxCollider>();
            lantai.size = new Vector3(40, 1, 40);
            lantai.center = Vector3.down * 0.5f;
            Physics.SyncTransforms();
            // Kotak sederhana seperti kabel dan pipa berada satu tingkat lebih dalam.
            foreach (var benda in root.Cast<Transform>().SelectMany(t => t.name == "Perabot" ? t.Cast<Transform>() : new[] { t }).ToArray())
            {
                if (DiDinding(benda)) continue;
                var titik = Badan(benda).SelectMany(m => m.sharedMesh.vertices.Select(m.transform.TransformPoint)).ToArray();
                if (titik.Length == 0) continue;
                diperiksa++;
                var kotak = Kotak(titik);
                var kaki = titik.Where(p => p.y < kotak.min.y + 0.012f).ToArray();
                var tumpuan = new List<Vector3>();
                bool sejenis = false;
                float celah = float.MaxValue;
                for (int i = 0, lompat = Mathf.Max(1, kaki.Length / 150); i < kaki.Length; i += lompat)
                {
                    float ini = float.MaxValue;
                    foreach (var h in Physics.RaycastAll(kaki[i] + Vector3.up * 0.03f, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore))
                        if (!h.collider.transform.IsChildOf(benda))
                        {
                            ini = Mathf.Min(ini, Mathf.Abs(h.distance - 0.03f));
                            sejenis |= h.collider.transform.parent != null && h.collider.transform.parent.name == benda.name;
                        }
                    celah = Mathf.Min(celah, ini);
                    if (ini < 0.025f) tumpuan.Add(kaki[i]);
                }
                string ket = $"{nama} / {benda.name} di {kotak.center:F2}";
                if (celah > 0.012f) { salah.Add($"{celah * 100:F1} cm di atas tumpuannya: {ket}"); continue; }
                // Titik beratnya harus berada di atas tumpuan, kalau tidak benda itu akan jatuh.
                var alas = Kotak(tumpuan);
                if (benda.name.EndsWith("(sandar)")) continue;
                float lebar = Mathf.Max(alas.size.x, alas.size.z);
                if (kotak.size.y > 0.1f && kotak.size.y > 8f * lebar) { salah.Add($"berdiri di ujungnya: {ket}, tinggi {kotak.size.y:F2} alas {lebar:F3}"); continue; }
                // Kursi plastik yang ditumpuk saling mengunci.
                if (sejenis) continue;
                alas.Expand(new Vector3(0.03f, 10f, 0.03f));
                var berat = TitikBerat(benda);
                if (!alas.Contains(new Vector3(berat.x, alas.center.y, berat.z))) salah.Add($"menggantung di tepi: {ket}, tumpuan {alas.center:F2} {alas.size:F2}");
            }
            Bersihkan();
        }
        Assert.Greater(diperiksa, 200);
        Assert.IsEmpty(salah, salah.Count + " benda:\n" + string.Join("\n", salah));
    }

    [Test]
    public void YangDigantungMenempelDiDinding()
    {
        var salah = new List<string>();
        int diperiksa = 0;
        foreach (var nama in Prefab().Where(n => n.StartsWith("Set ")))
        {
            Pasang(nama);
            foreach (Transform benda in root)
            {
                if (!benda.name.EndsWith("(gantung)")) continue;
                diperiksa++;
                var kotak = Kotak(Badan(benda).SelectMany(m => m.sharedMesh.vertices.Select(m.transform.TransformPoint)));
                if (kotak.min.z > 0.035f || kotak.size.y < kotak.size.z) salah.Add($"{nama} / {benda.name}: {kotak.min.z * 100:F1} cm dari dinding, ukuran {kotak.size:F2}");
            }
            Bersihkan();
        }
        Assert.Greater(diperiksa, 0);
        Assert.IsEmpty(salah, string.Join("\n", salah));
    }

    /// <summary>Gerendel peti yang tertinggal di udara saat tutupnya dibuka terlihat persis seperti kunci.</summary>
    [Test]
    public void GerendelIkutTutupnya()
    {
        var salah = new HashSet<string>();
        var peti = new HashSet<string>();
        foreach (var nama in Prefab())
        {
            Pasang(nama);
            foreach (var s in root.GetComponentsInChildren<Searchable>().Where(s => !s.frontOnly))
            {
                var ruang = s.front;
                peti.Add(s.body.name);
                Bounds Lokal(MeshFilter m) => Kotak(m.sharedMesh.vertices.Select(v => ruang.InverseTransformPoint(m.transform.TransformPoint(v))));
                foreach (var engsel in s.parts.Select(p => p.hinge))
                {
                    float bawah = engsel.GetComponentsInChildren<MeshFilter>().Where(m => !m.name.Contains("latch")).Min(m => Lokal(m).min.y);
                    foreach (var m in ruang.GetComponentsInChildren<MeshFilter>())
                        if (m.name.Contains("latch") && !s.parts.Any(p => m.transform.IsChildOf(p.hinge)) && Lokal(m).max.y > bawah + 0.01f) salah.Add($"{s.body.name}: {m.name}");
                }
            }
            Bersihkan();
        }
        Assert.Greater(peti.Count, 3);
        Assert.IsEmpty(salah, string.Join("\n", salah));
    }
}
