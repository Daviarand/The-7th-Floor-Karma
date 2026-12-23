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

    /// <summary>Perabot dinding tidak boleh menutup pintu atau menghalangi tatapan ke tempat kunci.</summary>
    [UnityTest]
    public IEnumerator PerabotTidakMenghalangiPintuDanKunci()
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
            foreach (var isi in Object.FindObjectsByType<RoomContent>(FindObjectsSortMode.None))
                foreach (var titik in isi.keySpots)
                    if (!BisaDitatap(titik.position)) gagal.Add($"seed {s} {isi.type}/{titik.name}");
        }
        Assert.IsEmpty(gagal, string.Join("\n", gagal));
    }

    // Ada tempat berdiri yang terjangkau, dalam jarak ambil, tanpa benda padat di antaranya.
    bool BisaDitatap(Vector3 benda)
    {
        var ruang = Builder.Layout.RoomAt(Sel(benda))?.Type;
        var jalur = new NavMeshPath();
        for (float r = 0.5f; r <= 1.9f; r += 0.2f)
            for (int i = 0; i < 24; i++)
            {
                var kaki = new Vector3(benda.x, 0, benda.z) + Quaternion.Euler(0, i * 15f, 0) * Vector3.forward * r;
                if (!NavMesh.SamplePosition(kaki, out var pijak, 0.15f, NavMesh.AllAreas) || Builder.Layout.RoomAt(Sel(pijak.position))?.Type != ruang) continue;
                var mata = new Vector3(pijak.position.x, 1.58f, pijak.position.z);
                if (Vector3.Distance(mata, benda) > 2.4f) continue;
                if (Physics.Linecast(mata, Vector3.MoveTowards(benda, mata, 0.12f), ~0, QueryTriggerInteraction.Ignore)) continue;
                NavMesh.CalculatePath(Builder.PlayerSpawn, pijak.position, NavMesh.AllAreas, jalur);
                if (jalur.status == NavMeshPathStatus.PathComplete) return true;
            }
        return false;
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
