using System.Linq;
using NUnit.Framework;
using SeventhFloor;
using UnityEngine;

public class DifficultyTests
{
    const float LariPemain = 6f;

    [Test]
    public void SedangSamaDenganAngelYangSudahAdil()
    {
        var m = DifficultyRules.For(Difficulty.Medium);
        CollectionAssert.AreEqual(new[] { 3.8f, 4.2f, 4.6f }, m.Chase);
        Assert.AreEqual(5.2f, m.Rage);
        Assert.AreEqual(12f, m.Sight);
        Assert.AreEqual(new Vector2(6, 10), m.Search);
        Assert.AreEqual(new Vector2(6, 9), m.Stare);
        Assert.AreEqual(3, m.Lives);
        Assert.IsFalse(m.KeyHint);
        Assert.IsTrue(m.RemembersMap);
    }

    [Test]
    public void TiapTingkatLebihBeratDariSebelumnya()
    {
        var semua = new[] { Difficulty.Easy, Difficulty.Medium, Difficulty.Hard }.Select(DifficultyRules.For).ToArray();
        for (int i = 1; i < semua.Length; i++)
        {
            var (a, b) = (semua[i - 1], semua[i]);
            for (int k = 0; k < 3; k++) Assert.Less(a.Chase[k], b.Chase[k]);
            Assert.Less(a.Rage, b.Rage);
            Assert.Less(a.Sight, b.Sight);
            Assert.Less(a.Search.y, b.Search.y);
            Assert.Greater(a.Stare.x, b.Stare.x);
            Assert.GreaterOrEqual(a.Lives, b.Lives);
        }
        foreach (var d in semua)
        {
            Assert.That(d.Chase, Is.Ordered);
            Assert.Less(d.Chase[2], d.Rage);
            Assert.Less(d.Rage, LariPemain, "Angel harus selalu bisa ditinggal lari");
            Assert.IsNotEmpty(d.Name);
            Assert.IsNotEmpty(d.Blurb);
        }
    }

    [Test]
    public void HanyaMudahMemberiPetunjukDanHanyaSulitMelupakanPeta()
    {
        Assert.IsTrue(DifficultyRules.For(Difficulty.Easy).KeyHint);
        Assert.IsFalse(DifficultyRules.For(Difficulty.Hard).KeyHint);
        Assert.IsTrue(DifficultyRules.For(Difficulty.Easy).RemembersMap);
        Assert.IsFalse(DifficultyRules.For(Difficulty.Hard).RemembersMap);
        Assert.AreEqual(2, DifficultyRules.For(Difficulty.Hard).Lives);
    }

    [Test]
    public void KesulitanBertahanSampaiPermainanBaru()
    {
        RunSession.NewGame(5, Difficulty.Hard);
        RunSession.BeginRun();
        Assert.AreEqual(2, RunSession.Current.Lives);
        RunSession.Retry();
        RunSession.BeginRun();
        Assert.AreEqual(Difficulty.Hard, RunSession.Difficulty);
        Assert.AreEqual(2, RunSession.Current.Lives);
        RunSession.NewGame(6);
        Assert.AreEqual(Difficulty.Medium, RunSession.Difficulty);
    }
}
