using System.Collections;
using System.Linq;
using NUnit.Framework;
using SeventhFloor;
using UnityEngine;
using UnityEngine.TestTools;

public class SearchTests : FloorTestBase
{
    Searchable BerisiKunci() => Builder.KeysLeft.First().GetComponentInParent<Searchable>();
    Searchable Kosong() => Builder.Furniture.First(f => f.Stored == 0 && f.Room != null);

    IEnumerator Hadapi(Searchable perabot)
    {
        var mata = TempatMembuka(perabot);
        Assert.IsNotNull(mata, perabot.label + " tidak bisa dijangkau");
        yield return Tatap(Tengah(perabot), mata.Value);
    }

    [UnityTest]
    public IEnumerator BukaAmbilTutup()
    {
        yield return SiapkanPemain();
        var kunci = Builder.KeysLeft.First();
        var perabot = BerisiKunci();
        float bunyi = 0;
        System.Action<Vector3, float> dengar = (_, r) => bunyi = r;
        Noise.Emitted += dengar;
        yield return Hadapi(perabot);
        Assert.AreEqual($"E - Buka {perabot.label}", ui.promptText.text);
        Assert.IsFalse(kunci.gameObject.activeInHierarchy, "kunci terlihat sebelum dibuka");
        Assert.IsTrue(interactor.TryInteract());
        Noise.Emitted -= dengar;
        Assert.AreEqual(Noise.Search, bunyi);
        Assert.IsTrue(kunci.gameObject.activeInHierarchy);
        // Ditekan lagi sebelum terbuka: tidak menutup dan tidak mengambil.
        interactor.TryInteract();
        Assert.IsTrue(perabot.IsOpen);
        Assert.AreEqual(0, RunSession.Current.Keys);
        yield return new WaitForSeconds(perabot.seconds + 0.2f);
        Assert.AreEqual("E - Ambil kunci", ui.promptText.text);
        Assert.IsTrue(interactor.TryInteract());
        Assert.AreEqual(1, RunSession.Current.Keys);
        Assert.IsTrue(perabot.IsOpen, "perabot tetap terbuka setelah isinya diambil");
        yield return null;
        yield return null;
        Assert.AreEqual($"E - Tutup {perabot.label}", ui.promptText.text);
        interactor.TryInteract();
        yield return new WaitForSeconds(perabot.seconds + 0.2f);
        Assert.IsFalse(perabot.IsOpen);
        StringAssert.EndsWith("(sudah diperiksa)", ui.promptText.text);
    }

    [UnityTest]
    public IEnumerator SemuaPerabotBergerakDanKembaliKeTempatnya()
    {
        yield return SiapkanPemain();
        Assert.AreEqual(Builder.Furniture.Count, Searchable.All.Count);
        foreach (var jenis in Builder.Furniture.GroupBy(f => f.body.name + f.name).Select(g => g.First()))
        {
            var awal = jenis.parts.Select(p => (p.hinge.localPosition, p.hinge.localRotation)).ToArray();
            jenis.seconds = 0.05f;
            jenis.Toggle();
            yield return new WaitForSeconds(0.12f);
            for (int i = 0; i < awal.Length; i++)
                Assert.IsTrue(Vector3.Distance(awal[i].localPosition, jenis.parts[i].hinge.localPosition) > 0.05f
                    || Quaternion.Angle(awal[i].localRotation, jenis.parts[i].hinge.localRotation) > 30f, $"{jenis.label} bagian {i} tidak bergerak");
            jenis.Toggle();
            yield return new WaitForSeconds(0.12f);
            for (int i = 0; i < awal.Length; i++)
            {
                Assert.Less(Vector3.Distance(awal[i].localPosition, jenis.parts[i].hinge.localPosition), 0.001f, jenis.label);
                Assert.Less(Quaternion.Angle(awal[i].localRotation, jenis.parts[i].hinge.localRotation), 0.1f, jenis.label);
            }
        }
    }

    [UnityTest]
    public IEnumerator PerabotKosongBisaDitutupLagi()
    {
        yield return SiapkanPemain();
        var perabot = Kosong();
        perabot.Interact();
        yield return new WaitForSeconds(perabot.seconds + 0.1f);
        Assert.AreEqual($"E - Tutup {perabot.label}", perabot.Prompt);
        perabot.Interact();
        Assert.IsFalse(perabot.IsOpen);
    }

    /// <summary>Satu laci dibuka sendiri; laci lain di perabot yang sama tetap tertutup.</summary>
    [UnityTest]
    public IEnumerator LaciDibukaSatuPerSatu()
    {
        yield return SiapkanPemain();
        var bufet = Builder.Furniture.Where(f => f.Room != null).GroupBy(f => f.body).First(g => g.Count(f => f.label == "laci") >= 3).ToList();
        foreach (var laci in bufet)
        {
            var tertutup = bufet.Select(f => f.parts[0].hinge.localPosition).ToArray();
            yield return Hadapi(laci);
            Assert.IsTrue(interactor.TryInteract());
            yield return new WaitForSeconds(laci.seconds + 0.1f);
            for (int i = 0; i < bufet.Count; i++)
            {
                bool ini = bufet[i] == laci;
                Assert.AreEqual(ini, bufet[i].IsOpen, bufet[i].name);
                Assert.AreEqual(ini, Vector3.Distance(tertutup[i], bufet[i].parts[0].hinge.localPosition) > 0.1f, bufet[i].name);
            }
            // Ditutup lagi supaya tidak menghalangi laci di bawahnya.
            if (laci.IsOpen) laci.Toggle();
            yield return new WaitForSeconds(laci.seconds + 0.1f);
        }
    }

    static Bounds Ukuran(Component benda) =>
        benda.GetComponentsInChildren<MeshRenderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });

    /// <summary>Kunci, koin, baterai, dan catatan harus rebah di alasnya: tidak melayang, tidak tenggelam, dan tidak kebesaran.</summary>
    [UnityTest]
    public IEnumerator SemuaIsiTergeletakDiAlasnya()
    {
        yield return null;
        var gagal = new System.Collections.Generic.List<string>();
        var jenis = new System.Collections.Generic.HashSet<string>();
        for (int s = 0; s < 8; s++)
        {
            Builder.Build(s, s);
            yield return null;
            foreach (var perabot in Builder.Furniture.Where(f => f.Stored > 0))
            {
                perabot.Toggle();
                // Alas yang sebenarnya, dari bentuk modelnya; tutup dan daun pintu bukan alas.
                var daun = Builder.Furniture.Where(f => f.body == perabot.body).SelectMany(f => f.parts).Where(p => p.turn != Vector3.zero).Select(p => p.hinge).ToList();
                var alas = perabot.body.GetComponentsInChildren<MeshFilter>()
                    .Where(m => (m.GetComponentInParent<IInteractable>() is Searchable || m.GetComponentInParent<IInteractable>() == null) && !daun.Any(d => m.transform.IsChildOf(d)))
                    .Select(m => { var c = m.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = m.sharedMesh; return c; }).ToList();
                Physics.SyncTransforms();
                foreach (var benda in perabot.GetComponentsInChildren<MonoBehaviour>().Where(b => b is IInteractable && !(b is Searchable)))
                {
                    var r = Ukuran(benda);
                    string nama = $"seed {s} {perabot.body.name}/{perabot.name}/{benda.GetType().Name}";
                    jenis.Add(benda.GetType().Name);
                    float besar = Mathf.Max(r.size.x, r.size.y, r.size.z);
                    if (besar < 0.05f || besar > 0.26f) gagal.Add($"{nama}: ukuran {besar:F2} m");
                    var kena = alas.Select(c => c.Raycast(new Ray(new Vector3(r.center.x, r.max.y + 0.05f, r.center.z), Vector3.down), out var h, 2f) ? h.distance : 9f).Min();
                    float celah = r.min.y - (r.max.y + 0.05f - kena);
                    if (Mathf.Abs(celah) > 0.012f) gagal.Add($"{nama}: {celah * 100f:F1} cm dari alasnya");
                }
                foreach (var c in alas) Object.Destroy(c);
            }
        }
        Assert.AreEqual(4, jenis.Count, string.Join(", ", jenis));
        Assert.IsEmpty(gagal, string.Join("\n", gagal));
    }

    [UnityTest]
    public IEnumerator KoinDiLantaiTidakMelayang()
    {
        Builder.Build(2, 2);
        yield return null;
        var koin = Builder.GetComponentsInChildren<CoinItem>();
        Assert.AreEqual(15, koin.Length);
        foreach (var k in koin)
        {
            var r = Ukuran(k);
            Assert.That(r.min.y, Is.InRange(-0.002f, 0.025f), $"{k.transform.position}");
            Assert.Less(r.size.y, 0.03f, "koin tidak rebah");
        }
    }
}
