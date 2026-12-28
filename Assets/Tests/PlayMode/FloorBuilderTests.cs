using System.Collections;
using System.Linq;
using NUnit.Framework;
using SeventhFloor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

public class FloorBuilderTests : FloorTestBase
{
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
            Assert.AreEqual(3, Builder.KeysLeft.Count(), $"seed {s}");
            foreach (var room in Builder.Layout.Rooms.Where(r => r.Type != RoomType.Lobi))
                Assert.GreaterOrEqual(Builder.Furniture.Where(f => f.Room == room.Type).Select(f => f.body).Distinct().Count(), 3, $"seed {s} {room.Type}: perabot yang bisa dibuka terlalu sedikit");
            var lift = Object.FindObjectsByType<LiftExit>(FindObjectsSortMode.None).Single();
            PastikanTercapai(Builder.PlayerSpawn, lift.transform.position, $"seed {s} lift", false);
            PastikanTercapai(Builder.PlayerSpawn, Builder.AngelSpawn, $"seed {s} angel");
        }
    }

    /// <summary>Perabot dinding tidak boleh menutup pintu, dan semua yang bisa dibuka di ruangan harus terjangkau.</summary>
    [UnityTest]
    public IEnumerator PintuTidakTertutupDanPerabotBisaDibuka()
    {
        var gagal = new System.Collections.Generic.List<string>();
        for (int s = 0; s < 20; s++)
        {
            Builder.Build(s, s);
            yield return null;
            Assert.Greater(Object.FindObjectsByType<WallSet>(FindObjectsSortMode.None).Length, 25, $"seed {s}: ruangan sepi");
            var jalur = new NavMeshPath();
            foreach (var pintu in Door.All)
            {
                var t = pintu.transform;
                bool lewat = NavMesh.SamplePosition(t.position + t.forward * 0.9f, out var a, 0.35f, NavMesh.AllAreas)
                    && NavMesh.SamplePosition(t.position - t.forward * 0.9f, out var b, 0.35f, NavMesh.AllAreas)
                    && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, jalur) && jalur.status == NavMeshPathStatus.PathComplete
                    && Enumerable.Range(1, jalur.corners.Length - 1).Sum(i => Vector3.Distance(jalur.corners[i - 1], jalur.corners[i])) < 3f;
                if (!lewat) gagal.Add($"seed {s} pintu {t.position}");
            }
            foreach (var f in Builder.Furniture)
                if (TempatMembuka(f) == null) gagal.Add($"seed {s} {f.Room}/{f.body.parent.name}/{f.body.name}/{f.name} {f.Aim}");
        }
        Assert.IsEmpty(gagal, string.Join("\n", gagal));
    }

    [UnityTest]
    public IEnumerator IsiLantaiSesuaiDesain()
    {
        Builder.Build(5, 5);
        yield return null;
        Assert.AreEqual(3, Object.FindObjectsByType<KeyItem>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
        Assert.AreEqual(0, Object.FindObjectsByType<KeyItem>(FindObjectsSortMode.None).Length, "kunci terlihat sebelum perabotnya dibuka");
        var koin = Object.FindObjectsByType<CoinItem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Assert.AreEqual(20, koin.Length);
        Assert.AreEqual(5, koin.Count(k => k.Stored));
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
            var baru = Builder.KeysLeft.Select(k => k.GetComponentInParent<Searchable>().transform.position).ToArray();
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
