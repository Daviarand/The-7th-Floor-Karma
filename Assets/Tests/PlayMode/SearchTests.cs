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
        foreach (var jenis in Builder.Furniture.GroupBy(f => f.label).Select(g => g.First()))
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

    [UnityTest]
    public IEnumerator SemuaIsiBerukuranWajarDanDekatPerabotnya()
    {
        yield return null;
        for (int s = 0; s < 6; s++)
        {
            Builder.Build(s, s);
            yield return null;
            foreach (var perabot in Builder.Furniture.Where(f => f.Stored > 0))
            {
                perabot.Toggle();
                foreach (var kunci in perabot.GetComponentsInChildren<KeyItem>())
                {
                    var r = kunci.GetComponentsInChildren<Renderer>().Select(x => x.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
                    Assert.That(Mathf.Max(r.size.x, r.size.y, r.size.z), Is.InRange(0.08f, 0.3f), $"seed {s} {perabot.label}");
                    var area = perabot.transform.Find("Area Tatap").GetComponent<BoxCollider>().bounds;
                    area.Expand(0.25f);
                    Assert.IsTrue(area.Contains(r.center), $"seed {s} {perabot.label}: kunci di luar perabot");
                }
            }
        }
    }
}
