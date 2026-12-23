using System.Collections;
using System.Linq;
using NUnit.Framework;
using SeventhFloor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

public class FloorBuilderTests : FloorTestBase
{
    static Vector2Int Sel(Vector3 p) => new Vector2Int(
        Mathf.RoundToInt(p.x / FloorLayout.CellSize + (FloorLayout.Size - 1) * 0.5f),
        Mathf.RoundToInt(p.z / FloorLayout.CellSize + (FloorLayout.Size - 1) * 0.5f));

    void PastikanTercapai(Vector3 dari, Vector3 ke, string nama, bool ruanganSama = true)
    {
        Assert.IsTrue(NavMesh.SamplePosition(dari, out var a, 1f, NavMesh.AllAreas), $"{nama}: titik mulai di luar NavMesh");
        var lantai = new Vector3(ke.x, 0f, ke.z);
        Assert.IsTrue(NavMesh.SamplePosition(lantai, out var b, 1.8f, NavMesh.AllAreas), $"{nama}: tidak ada pijakan di dekatnya");
        // Pijakan di balik dinding tidak dihitung: pemain harus berada di ruangan yang sama.
        if (ruanganSama) Assert.AreEqual(Builder.Layout.RoomAt(Sel(ke))?.Type, Builder.Layout.RoomAt(Sel(b.position))?.Type, $"{nama}: pijakan ada di luar ruangan");
        var path = new NavMeshPath();
        NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path);
        Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, $"{nama}: jalur terputus");
    }

    [UnityTest]
    public IEnumerator SemuaKunciDanLiftBisaDicapai()
    {
        for (int s = 0; s < 20; s++)
        {
            Builder.Build(s, s);
            yield return null;
            foreach (var kunci in Object.FindObjectsByType<KeyItem>(FindObjectsSortMode.None))
                PastikanTercapai(Builder.PlayerSpawn, kunci.transform.position, $"seed {s} kunci {kunci.transform.position}");
            foreach (var isi in Object.FindObjectsByType<RoomContent>(FindObjectsSortMode.None))
                foreach (var titik in isi.keySpots)
                    PastikanTercapai(Builder.PlayerSpawn, titik.position, $"seed {s} {isi.type}/{titik.name}");
            var lift = Object.FindObjectsByType<LiftExit>(FindObjectsSortMode.None).Single();
            PastikanTercapai(Builder.PlayerSpawn, lift.transform.position, $"seed {s} lift", false);
            PastikanTercapai(Builder.PlayerSpawn, Builder.AngelSpawn, $"seed {s} angel");
        }
    }

    [UnityTest]
    public IEnumerator IsiLantaiSesuaiDesain()
    {
        Builder.Build(5, 5);
        yield return null;
        Assert.AreEqual(3, Object.FindObjectsByType<KeyItem>(FindObjectsSortMode.None).Length);
        Assert.AreEqual(20, Object.FindObjectsByType<CoinItem>(FindObjectsSortMode.None).Length);
        Assert.AreEqual(8, Object.FindObjectsByType<RoomContent>(FindObjectsSortMode.None).Length);
        Assert.IsTrue(Builder.IsReady);
    }

    [UnityTest]
    public IEnumerator AngelMulaiJauhDariPemain()
    {
        for (int s = 0; s < 20; s++)
        {
            Builder.Build(s, s);
            yield return null;
            Assert.GreaterOrEqual(Vector3.Distance(Builder.PlayerSpawn, Builder.AngelSpawn), 15f, $"seed {s}");
        }
    }

    [UnityTest]
    public IEnumerator KunciTidakMunculDuaKaliDiTempatYangSama()
    {
        var bekas = new System.Collections.Generic.HashSet<string>();
        Vector3[] lama = { };
        for (int i = 0; i < 25; i++)
        {
            Builder.Build(6, i, bekas);
            yield return null;
            var baru = Object.FindObjectsByType<KeyItem>(FindObjectsSortMode.None).Select(k => k.transform.position).ToArray();
            CollectionAssert.IsEmpty(baru.Intersect(lama), $"percobaan {i}");
            lama = baru;
        }
    }

    [UnityTest]
    public IEnumerator MembangunUlangTidakMenggandakanObjek()
    {
        Builder.Build(3, 3);
        yield return null;
        int pertama = Builder.GetComponentsInChildren<Transform>().Length;
        Builder.Build(3, 3);
        yield return null;
        Assert.AreEqual(pertama, Builder.GetComponentsInChildren<Transform>().Length);
    }

    [UnityTest]
    public IEnumerator TitikJauhBenarBenarJauhDanTidakTerlihat()
    {
        Builder.Build(4, 4);
        yield return null;
        foreach (var pintu in Door.All) pintu.Open();
        yield return new WaitForSeconds(0.7f);
        // Dicoba dari setiap ambang pintu, karena dari sana pandangan paling jauh.
        foreach (var pintu in Door.All)
        {
            var mata = pintu.transform.position + Vector3.up * 1.68f;
            for (int i = 0; i < 5; i++)
            {
                var titik = Builder.FarPointFrom(mata);
                Assert.GreaterOrEqual(Vector3.Distance(titik, pintu.transform.position), 14.5f);
                Assert.IsTrue(Physics.Linecast(mata, titik + Vector3.up * 1.1f, ~0, QueryTriggerInteraction.Ignore), "Angel muncul di depan mata");
                PastikanTercapai(Builder.PlayerSpawn, titik, "titik jauh");
            }
        }
    }
}
