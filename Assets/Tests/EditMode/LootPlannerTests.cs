using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SeventhFloor;

public class LootPlannerTests
{
    static readonly RoomType[] Ruangan = Enum.GetValues(typeof(RoomType)).Cast<RoomType>().Where(r => r != RoomType.Lobi).ToArray();

    // Empat perabot di tiap ruangan, dua di lobi, dan enam di lorong.
    static List<RoomType?> Perabot() => Ruangan.SelectMany(r => Enumerable.Repeat((RoomType?)r, 4))
        .Concat(Enumerable.Repeat((RoomType?)RoomType.Lobi, 2)).Concat(Enumerable.Repeat((RoomType?)null, 6)).ToList();

    [Test]
    public void KunciSelaluDiRuanganYangDipilih([NUnit.Framework.Range(0, 19)] int seed)
    {
        var letak = Perabot();
        var kunci = new[] { Ruangan[seed % 7], Ruangan[(seed + 2) % 7], Ruangan[(seed + 5) % 7] };
        var catatan = new[] { Ruangan[(seed + 1) % 7], Ruangan[(seed + 3) % 7], Ruangan[(seed + 4) % 7], Ruangan[(seed + 6) % 7] };
        var hasil = LootPlanner.Plan(letak, kunci, catatan, 5, 5, null, new Random(seed));
        Assert.AreEqual(letak.Count, hasil.Length);
        CollectionAssert.AreEquivalent(kunci, Enumerable.Range(0, hasil.Length).Where(i => hasil[i].Contains(Loot.Key)).Select(i => letak[i].Value));
        CollectionAssert.AreEquivalent(catatan, Enumerable.Range(0, hasil.Length).Where(i => hasil[i].Contains(Loot.Note)).Select(i => letak[i].Value));
        var baterai = Enumerable.Range(0, hasil.Length).Where(i => hasil[i].Contains(Loot.Battery)).Select(i => letak[i]).ToList();
        Assert.AreEqual(5, baterai.Count);
        CollectionAssert.AllItemsAreUnique(baterai, "baterai menumpuk di satu ruangan");
        CollectionAssert.DoesNotContain(baterai, null);
        Assert.AreEqual(5, hasil.Sum(h => h.Count(x => x == Loot.Coin)));
        Assert.LessOrEqual(hasil.Max(h => h.Count), 1, "perabot masih banyak yang kosong");
    }

    [Test]
    public void TempatKunciSebelumnyaDihindari()
    {
        var letak = Perabot();
        var kunci = new[] { Ruangan[0], Ruangan[1], Ruangan[2] };
        var lama = new HashSet<int>();
        for (int i = 0; i < 40; i++)
        {
            var hasil = LootPlanner.Plan(letak, kunci, new RoomType[0], 5, 5, lama, new Random(i));
            var baru = Enumerable.Range(0, hasil.Length).Where(n => hasil[n].Contains(Loot.Key)).ToHashSet();
            Assert.IsFalse(baru.Overlaps(lama), $"percobaan {i}");
            lama = baru;
        }
    }

    [Test]
    public void PerabotSedikitTetapMemuatSemuanya()
    {
        var letak = new List<RoomType?> { RoomType.Dapur, RoomType.Gudang };
        var hasil = LootPlanner.Plan(letak, new[] { RoomType.Dapur }, new[] { RoomType.Dapur }, 3, 2, new HashSet<int> { 0 }, new Random(1));
        Assert.AreEqual(1, hasil[0].Count(x => x == Loot.Key));
        Assert.AreEqual(7, hasil.Sum(h => h.Count));
        Assert.Throws<InvalidOperationException>(() => LootPlanner.Plan(letak, new[] { RoomType.KamarMandi }, new RoomType[0], 0, 0, null, new Random(1)));
    }
}
