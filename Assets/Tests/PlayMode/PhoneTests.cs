using System.Collections;
using System.Linq;
using NUnit.Framework;
using SeventhFloor;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>HP di tangan, peta gelap, dan pesan lama dari Ibu.</summary>
public class PhoneTests
{
    static IEnumerator Muat(int seed, Difficulty tingkat = Difficulty.Medium, bool lanjut = false)
    {
        if (!lanjut) RunSession.NewGame(seed, tingkat);
        Time.timeScale = 10f;
        yield return SceneManager.LoadSceneAsync("MainScene");
        float akhir = Time.realtimeSinceStartup + 10f;
        while (GameObject.Find("ControlHUD") == null)
        {
            Assert.Less(Time.realtimeSinceStartup, akhir, "layar tidak pernah terang");
            yield return null;
        }
        Time.timeScale = 1f;
        AngelAI.Instance.StopHunt();
    }

    [UnityTearDown]
    public IEnumerator Bersihkan()
    {
        Time.timeScale = 1f;
        MapFog.RevealAll = false;
        PlayerPrefs.DeleteKey("LoopCount");
        var kosong = SceneManager.CreateScene("Kosong " + System.Guid.NewGuid());
        var lama = SceneManager.GetActiveScene();
        SceneManager.SetActiveScene(kosong);
        yield return SceneManager.UnloadSceneAsync(lama);
    }

    static void Ke(Vector2Int sel)
    {
        var lantai = FloorBuilder.Instance;
        Object.FindFirstObjectByType<PlayerMovement>().Teleport(lantai.NearestWalkable(lantai.transform.TransformPoint(lantai.Layout.CellCenter(sel))), Quaternion.identity);
    }

    static bool Teks(string isi) => Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Any(t => t.text.Contains(isi));

    [UnityTest]
    public IEnumerator TerangkatMenampilkanTempatLaluMatiSetelahKunciKetiga()
    {
        yield return Muat(27);
        var hp = Object.FindFirstObjectByType<PhoneController>();
        var peta = Object.FindFirstObjectByType<PhoneMap>();
        var kamera = Object.FindFirstObjectByType<MinimapCamera>().GetComponent<Camera>();
        yield return null;
        Assert.IsFalse(hp.Visible);
        Assert.IsFalse(kamera.enabled, "peta digambar padahal HP tersimpan");
        hp.SendMessage("TogglePhone");
        yield return new WaitForSeconds(0.6f);
        Assert.IsTrue(hp.device.gameObject.activeInHierarchy);
        Assert.IsTrue(kamera.enabled);
        Assert.AreEqual("Lobi Lift", peta.placeText.text);
        Assert.AreEqual(0.48f, (float)kamera.targetTexture.width / kamera.targetTexture.height, 0.001f, "peta gepeng");

        // Saat pemain tidak bisa bergerak, HP turun dulu lalu kembali.
        Assert.IsTrue(hp.IsOpen);
        Object.FindFirstObjectByType<PlayerMovement>().Frozen = true;
        yield return new WaitForSeconds(0.6f);
        Assert.IsFalse(hp.Visible);
        Object.FindFirstObjectByType<PlayerMovement>().Frozen = false;
        yield return new WaitForSeconds(0.6f);
        Assert.IsTrue(hp.Visible);

        for (int i = 0; i < 3; i++) RunSession.Current.TakeKey();
        yield return null;
        Assert.IsTrue(hp.Dying, "layar tidak berkedip dulu");
        yield return new WaitForSeconds(hp.dyingSeconds + 0.6f);
        Assert.IsFalse(hp.Visible);
        hp.SendMessage("TogglePhone");
        yield return null;
        Assert.IsFalse(hp.IsOpen);
        Assert.IsTrue(Teks("HP-mu mati"));
    }

    [UnityTest]
    public IEnumerator HanyaSekitarPemainYangTerang([Values(Difficulty.Medium, Difficulty.Hard)] Difficulty tingkat)
    {
        yield return Muat(31, tingkat);
        var lantai = FloorBuilder.Instance;
        var kabut = MapFog.Instance;
        var awal = FloorLayout.CellAt(lantai.transform.InverseTransformPoint(GameObject.FindGameObjectWithTag("Player").transform.position));
        yield return new WaitForSeconds(0.8f);
        Assert.AreEqual(1f, kabut.Level(awal), 0.01f);
        var terjangkau = MapReach.From(lantai.Layout, awal, 2, lantai.IsDoorOpen);
        for (int x = 0; x < FloorLayout.Size; x++)
            for (int y = 0; y < FloorLayout.Size; y++)
                Assert.AreEqual(terjangkau.ContainsKey(new Vector2Int(x, y)), kabut.Level(new Vector2Int(x, y)) > 0f, $"sel {x},{y}");

        // Pergi jauh: tempat tadi tetap samar, kecuali di Sulit.
        var jarak = lantai.Layout.DistancesFrom(awal);
        var jauh = lantai.Layout.Rooms.Select(r => r.Area.min).OrderByDescending(c => jarak[c.x, c.y]).First();
        Ke(jauh);
        yield return new WaitForSeconds(0.9f);
        Assert.Greater(kabut.Level(jauh), 0.9f);
        Assert.AreEqual(tingkat == Difficulty.Hard ? 0f : kabut.remembered, kabut.Level(awal), 0.01f);
        if (tingkat == Difficulty.Hard) yield break;

        // Mati lalu mengulang: yang sudah dikenal tetap samar.
        RunSession.Retry();
        yield return Muat(0, lanjut: true);
        yield return new WaitForSeconds(0.8f);
        Assert.AreEqual(kabut.remembered, MapFog.Instance.Level(jauh), 0.01f);
        Assert.IsTrue(RunSession.KnownRooms.Contains(lantai.Layout.RoomAt(jauh).Value.Type));
    }

    [UnityTest]
    public IEnumerator PintuDibukaMembukaPetaDiBaliknya()
    {
        yield return Muat(33);
        var lantai = FloorBuilder.Instance;
        var ruang = lantai.Layout.Rooms.First(r => r.Type != RoomType.Lobi);
        var (sel, arah) = ruang.Area.allPositionsWithin.ToEnumerable().SelectMany(c => FloorLayout.Directions.Select(d => (c, d)))
            .First(e => lantai.Layout.GetEdge(e.c, e.d) == EdgeType.Door);
        var pintu = Door.All.OrderBy(d => Vector3.Distance(d.transform.position, lantai.Layout.CellCenter(sel) + new Vector3(arah.x, 0, arah.y) * 2f)).First();
        pintu.Close();
        Ke(sel);
        yield return new WaitForSeconds(0.6f);
        Assert.AreEqual(0f, MapFog.Instance.Target(sel + arah), "peta membocorkan isi di balik pintu tertutup");
        pintu.Open();
        yield return new WaitForSeconds(0.3f);
        Assert.Greater(MapFog.Instance.Target(sel + arah), 0.5f);
    }

    [UnityTest]
    public IEnumerator NamaRuanganBaruTampilSetelahDimasuki()
    {
        yield return Muat(34);
        var lantai = FloorBuilder.Instance;
        Object.FindFirstObjectByType<PhoneController>().SendMessage("TogglePhone");
        yield return new WaitForSeconds(0.5f);
        string[] Nama() => Object.FindObjectsByType<MapBlip>(FindObjectsSortMode.None).Select(b => b.label.text).Where(t => t != "").ToArray();
        CollectionAssert.AreEquivalent(new string[0], Nama().Where(n => n != "LIFT"), "nama ruangan bocor");
        var ruang = lantai.Layout.Rooms.First(r => r.Type != RoomType.Lobi);
        Ke(ruang.Area.min);
        yield return new WaitForSeconds(0.6f);
        // Ruangan yang sedang dimasuki tertulis di kartu bawah, bukan di peta.
        Assert.AreEqual(RoomScout.NameOf(ruang.Type), Object.FindFirstObjectByType<PhoneMap>().placeText.text);
        var luar = FloorLayout.Directions.SelectMany(d => ruang.Area.allPositionsWithin.ToEnumerable().Select(c => (c, d)))
            .First(e => lantai.Layout.GetEdge(e.c, e.d) == EdgeType.Door);
        Ke(luar.c + luar.d);
        yield return new WaitForSeconds(0.6f);
        CollectionAssert.Contains(Nama(), RoomScout.NameOf(ruang.Type));
    }

    [UnityTest]
    public IEnumerator PesanIbuMasukSetelahKunciPertama()
    {
        yield return Muat(35);
        var kotak = Object.FindFirstObjectByType<PhoneInbox>();
        Assert.IsNull(kotak.Waiting);
        RunSession.Current.TakeKey();
        Time.timeScale = 10f;
        float akhir = Time.realtimeSinceStartup + 6f;
        while (kotak.Waiting == null)
        {
            Assert.Less(Time.realtimeSinceStartup, akhir, "pesan tidak masuk");
            yield return null;
        }
        Assert.AreEqual("Sudah makan, Nak?", kotak.Waiting);
        // Selama HP tersimpan, pesannya menunggu.
        yield return new WaitForSeconds(kotak.seconds + 3f);
        Assert.IsNotNull(kotak.Waiting);
        Object.FindFirstObjectByType<PhoneController>().SendMessage("TogglePhone");
        yield return new WaitForSeconds(kotak.seconds + 3f);
        Assert.IsNull(kotak.Waiting);
    }
}

static class PerluasanUji
{
    public static System.Collections.Generic.IEnumerable<Vector2Int> ToEnumerable(this RectInt.PositionEnumerator p)
    {
        foreach (var c in p) yield return c;
    }
}
