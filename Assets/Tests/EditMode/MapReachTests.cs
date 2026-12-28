using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SeventhFloor;
using UnityEngine;

public class MapReachTests
{
    // Lorong lurus sepanjang sumbu x di baris 0; sisi lain semuanya dinding (nilai bawaan).
    static FloorLayout Lorong(int panjang)
    {
        var denah = new FloorLayout(0, new List<RoomPlacement>());
        for (int x = 0; x < panjang - 1; x++) denah.SetEdge(new Vector2Int(x, 0), Vector2Int.right, EdgeType.Open);
        return denah;
    }

    [Test]
    public void HanyaDuaLangkahYangTerlihat()
    {
        var hasil = MapReach.From(Lorong(8), new Vector2Int(3, 0), 2, (_, __) => true);
        CollectionAssert.AreEquivalent(new[] { 1, 2, 3, 4, 5 }, hasil.Keys.Select(c => c.x));
        Assert.IsTrue(hasil.Keys.All(c => c.y == 0), "menembus dinding");
        Assert.AreEqual(0, hasil[new Vector2Int(3, 0)]);
        Assert.AreEqual(2, hasil[new Vector2Int(5, 0)]);
    }

    [Test]
    public void PintuTertutupMenghalangi([Values] bool terbuka)
    {
        var denah = Lorong(8);
        denah.SetEdge(new Vector2Int(3, 0), Vector2Int.right, EdgeType.Door);
        var hasil = MapReach.From(denah, new Vector2Int(3, 0), 2, (_, __) => terbuka);
        Assert.AreEqual(terbuka, hasil.ContainsKey(new Vector2Int(4, 0)));
        Assert.IsTrue(hasil.ContainsKey(new Vector2Int(2, 0)));
    }

    [Test]
    public void DiLuarPetaTidakMenyala() =>
        Assert.IsEmpty(MapReach.From(Lorong(8), new Vector2Int(-1, 0), 2, (_, __) => true));

    [Test]
    public void IngatanPetaBertahanSetelahMatiTetapiHilangDiPutaranBaru()
    {
        RunSession.NewGame(1);
        RunSession.Explored.Add(Vector2Int.one);
        RunSession.KnownRooms.Add(RoomType.Dapur);
        RunSession.Retry();
        Assert.AreEqual(1, RunSession.Explored.Count);
        Assert.AreEqual(1, RunSession.KnownRooms.Count);
        RunSession.Retry(escaped: true);
        Assert.IsEmpty(RunSession.Explored);
        Assert.IsEmpty(RunSession.KnownRooms);
        RunSession.Explored.Add(Vector2Int.one);
        RunSession.NewGame(2);
        Assert.IsEmpty(RunSession.Explored);
    }
}
