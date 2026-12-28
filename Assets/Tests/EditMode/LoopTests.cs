using System.Linq;
using NUnit.Framework;
using SeventhFloor;
using UnityEngine;

/// <summary>Aturan tiap putaran cerita, simpanan, dan rekor.</summary>
public class LoopTests
{
    const string Kunci = "Floor7Simpanan";
    string simpanan;
    float?[] rekor;
    static readonly Difficulty[] Tingkat = { Difficulty.Easy, Difficulty.Medium, Difficulty.Hard };

    [SetUp]
    public void SimpanPunyaPemain()
    {
        simpanan = PlayerPrefs.HasKey(Kunci) ? PlayerPrefs.GetString(Kunci) : null;
        rekor = Tingkat.Select(Records.Best).ToArray();
        Bersihkan();
    }

    static void Bersihkan()
    {
        DevMode.End();
        PlayerPrefs.DeleteKey(Kunci);
        foreach (var t in Tingkat) PlayerPrefs.DeleteKey("Floor7Rekor" + t);
    }

    [TearDown]
    public void Kembalikan()
    {
        Bersihkan();
        if (simpanan != null) PlayerPrefs.SetString(Kunci, simpanan);
        for (int i = 0; i < Tingkat.Length; i++) if (rekor[i] != null) PlayerPrefs.SetFloat("Floor7Rekor" + Tingkat[i], rekor[i].Value);
    }

    [Test]
    public void TiapPutaranLebihBeratDanDiberitahukan()
    {
        var semua = Enumerable.Range(0, LoopRules.Count).Select(LoopRules.For).ToArray();
        Assert.AreEqual(1f, semua[0].AngelSpeed);
        Assert.AreEqual(0f, semua[0].DeadLamps);
        for (int i = 1; i < semua.Length; i++)
        {
            Assert.Greater(semua[i].AngelSpeed, semua[i - 1].AngelSpeed);
            Assert.Less(semua[i].Batteries, semua[i - 1].Batteries);
            Assert.GreaterOrEqual(semua[i].DeadLamps, semua[i - 1].DeadLamps);
            Assert.Greater(semua[i].Residue, semua[i - 1].Residue);
            Assert.IsNotEmpty(semua[i].Notice, "perubahannya tidak diberitahukan");
        }
        Assert.GreaterOrEqual(semua.Last().Batteries, 1);
        Assert.AreSame(semua.Last(), LoopRules.For(99));
    }

    [Test]
    public void AngelDiPutaranTerakhirTetapBisaDihindari()
    {
        // Pemain berlari 6 m/dtk; AngelAI membatasi kecepatannya di 5,8.
        foreach (var t in Tingkat)
        {
            var aturan = DifficultyRules.For(t);
            Assert.LessOrEqual(aturan.Chase[0] * LoopRules.For(2).AngelSpeed, 5.8f, t.ToString());
        }
    }

    [Test]
    public void LolosMenambahPutaranMatiTidak()
    {
        RunSession.NewGame(7);
        RunSession.Explored.Add(new Vector2Int(3, 4));
        RunSession.Retry();
        Assert.AreEqual(0, RunSession.Loop);
        Assert.AreEqual(1, RunSession.Explored.Count, "peta hilang padahal denahnya sama");
        for (int i = 1; i <= LoopRules.Count; i++)
        {
            Assert.IsFalse(RunSession.StoryDone);
            RunSession.Retry(escaped: true);
            Assert.AreEqual(i, RunSession.Loop);
        }
        Assert.IsTrue(RunSession.StoryDone);
        Assert.IsEmpty(RunSession.Explored);
    }

    [Test]
    public void SimpananMengembalikanSemuanya()
    {
        RunSession.NewGame(4321, Difficulty.Hard);
        RunSession.Retry(escaped: true);
        RunSession.CountDeath();
        RunSession.Retry();
        RunSession.Elapsed = 321.5f;
        RunSession.NotesFound.Add(RoomType.Dapur);
        RunSession.KnownRooms.Add(RoomType.KamarMandi);
        RunSession.Explored.Add(new Vector2Int(2, 11));
        int kunci = RunSession.KeySeed;
        SaveGame.Write();
        Assert.IsTrue(SaveGame.Exists);

        RunSession.NewGame(1);
        Assert.IsTrue(SaveGame.Load());
        Assert.AreEqual(4321, RunSession.Seed);
        Assert.AreEqual(Difficulty.Hard, RunSession.Difficulty);
        Assert.AreEqual(1, RunSession.Loop);
        Assert.AreEqual(2, RunSession.Attempt);
        Assert.AreEqual(kunci, RunSession.KeySeed, "letak kunci berubah setelah dilanjutkan");
        Assert.AreEqual(1, RunSession.Deaths);
        Assert.IsTrue(RunSession.RepeatingLoop);
        Assert.AreEqual(321.5f, RunSession.Elapsed);
        CollectionAssert.AreEqual(new[] { RoomType.Dapur }, RunSession.NotesFound);
        CollectionAssert.AreEqual(new[] { RoomType.KamarMandi }, RunSession.KnownRooms);
        CollectionAssert.AreEqual(new[] { new Vector2Int(2, 11) }, RunSession.Explored);
    }

    [Test]
    public void ModeDeveloperTidakMenyentuhSimpananDanRekor()
    {
        RunSession.NewGame(55);
        SaveGame.Write();
        DevMode.Begin();
        RunSession.NewGame(66);
        SaveGame.Write();
        SaveGame.Delete();
        Assert.IsFalse(Records.Submit(Difficulty.Medium, 10f));
        DevMode.End();
        Assert.IsNull(Records.Best(Difficulty.Medium));
        Assert.IsTrue(SaveGame.Load());
        Assert.AreEqual(55, RunSession.Seed);
    }

    [TestCase("bukan json")]
    [TestCase("")]
    [TestCase("{}")]
    [TestCase("{\"seed\":9,\"difficulty\":42}")]
    public void SimpananRusakDitolakTanpaMengubahPermainan(string isi)
    {
        RunSession.NewGame(77);
        PlayerPrefs.SetString(Kunci, isi);
        Assert.IsFalse(SaveGame.Load());
        Assert.AreEqual(77, RunSession.Seed);
    }

    [Test]
    public void RekorHanyaUntukWaktuYangLebihCepat()
    {
        Assert.IsNull(Records.Best(Difficulty.Easy));
        Assert.IsTrue(Records.Submit(Difficulty.Easy, 900f));
        Assert.IsFalse(Records.Submit(Difficulty.Easy, 900f));
        Assert.IsFalse(Records.Submit(Difficulty.Easy, 1000f));
        Assert.IsTrue(Records.Submit(Difficulty.Easy, 754.9f));
        Assert.AreEqual(754.9f, Records.Best(Difficulty.Easy));
        Assert.IsNull(Records.Best(Difficulty.Hard), "rekor tercampur antar kesulitan");
        Assert.AreEqual("12:34", Records.Format(754.9f));
        Assert.AreEqual("1:01:05", Records.Format(3665f));
    }
}
