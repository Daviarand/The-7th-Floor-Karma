using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using SeventhFloor;
using UnityEngine;

public class LayoutTests
{
    static string RoomKey(FloorLayout l) =>
        string.Join("|", l.Rooms.OrderBy(r => r.Type).Select(r => $"{r.Type}:{r.Area}"));

    static string FullKey(FloorLayout l)
    {
        var sb = new StringBuilder(RoomKey(l));
        for (int x = 0; x < FloorLayout.Size; x++)
            for (int y = 0; y < FloorLayout.Size; y++)
                sb.Append((int)l.GetEdge(new Vector2Int(x, y), Vector2Int.right))
                  .Append((int)l.GetEdge(new Vector2Int(x, y), Vector2Int.up));
        return sb.ToString();
    }

    [Test]
    public void SeribuDenahSelaluValid()
    {
        for (int s = 0; s < 1000; s++)
            Assert.IsTrue(FloorLayoutValidator.IsValid(FloorLayoutGenerator.Generate(s), out var why), $"seed {s}: {why}");
    }

    [Test]
    public void DenahCadanganValid()
    {
        Assert.IsTrue(FloorLayoutGenerator.TryGenerate(FloorLayoutGenerator.FallbackSeed, out var layout));
        Assert.IsTrue(FloorLayoutValidator.IsValid(layout, out var why), why);
    }

    [Test]
    public void SeedSamaMenghasilkanDenahSama() =>
        Assert.AreEqual(FullKey(FloorLayoutGenerator.Generate(42)), FullKey(FloorLayoutGenerator.Generate(42)));

    [Test]
    public void SeedBerbedaMenghasilkanDenahBerbeda()
    {
        var unik = new HashSet<string>();
        for (int s = 1; s <= 20; s++) unik.Add(RoomKey(FloorLayoutGenerator.Generate(s)));
        Assert.GreaterOrEqual(unik.Count, 15);
    }

    [Test]
    public void KunciDiTigaRuanganBerbedaBukanLobi()
    {
        for (int s = 0; s < 1000; s++)
        {
            var kunci = KeyPlanner.Pick(FloorLayoutGenerator.Generate(s), s);
            Assert.AreEqual(3, kunci.Distinct().Count(), $"seed {s}");
            CollectionAssert.DoesNotContain(kunci, RoomType.Lobi, $"seed {s}");
        }
    }

    [Test]
    public void MinimalSatuKunciJauhDariLobi()
    {
        for (int s = 0; s < 1000; s++)
        {
            var l = FloorLayoutGenerator.Generate(s);
            var kunci = KeyPlanner.Pick(l, s);
            int batas = l.Rooms.Where(r => r.Type != RoomType.Lobi)
                .Select(r => l.DistanceFromLobby(r.Type)).OrderByDescending(d => d).ElementAt(2);
            Assert.IsTrue(kunci.Any(k => l.DistanceFromLobby(k) >= batas), $"seed {s}");
        }
    }

    [Test]
    public void ValidatorMenolakRuanganTanpaPintu()
    {
        var l = FloorLayoutGenerator.Generate(7);
        var gudang = l.Rooms.First(r => r.Type == RoomType.Gudang).Area;
        foreach (var cell in gudang.allPositionsWithin)
            foreach (var dir in FloorLayout.Directions)
                if (!gudang.Contains(cell + dir)) l.SetEdge(cell, dir, EdgeType.Wall);
        Assert.IsFalse(FloorLayoutValidator.IsValid(l, out _));
    }

    [Test]
    public void TepiPetaSelaluDinding()
    {
        var l = FloorLayoutGenerator.Generate(3);
        Assert.AreEqual(EdgeType.Wall, l.GetEdge(new Vector2Int(0, 5), Vector2Int.left));
        Assert.AreEqual(EdgeType.Wall, l.GetEdge(new Vector2Int(FloorLayout.Size - 1, 5), Vector2Int.right));
    }

    [Test]
    public void TengahPetaBeradaDiTitikNol()
    {
        var l = FloorLayoutGenerator.Generate(3);
        Assert.AreEqual(new Vector3(-22, 0, -22), l.CellCenter(Vector2Int.zero));
        Assert.AreEqual(new Vector3(22, 0, 22), l.CellCenter(new Vector2Int(11, 11)));
    }
}
