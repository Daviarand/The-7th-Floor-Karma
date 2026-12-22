using System.Collections.Generic;
using NUnit.Framework;
using SeventhFloor;
using UnityEngine;

public class AngelBrainTests
{
    static readonly Vector3 Pemain = new Vector3(5, 0, 5);
    static readonly Vector3 Suara = new Vector3(-8, 0, 2);
    int patroli;
    AngelBrain otak;

    [SetUp]
    public void Siapkan()
    {
        patroli = 0;
        otak = new AngelBrain(() => new Vector3(100 + ++patroli, 0, 0), p => p + Vector3.right);
    }

    [Test]
    public void PatroliBerpindahSetiapSampai()
    {
        otak.Tick(0, false, Pemain, false);
        Assert.AreEqual(AngelState.Patrol, otak.State);
        var pertama = otak.Destination;
        otak.Tick(1, false, Pemain, false);
        Assert.AreEqual(pertama, otak.Destination);
        otak.Tick(2, false, Pemain, true);
        Assert.AreNotEqual(pertama, otak.Destination);
    }

    [Test]
    public void MelihatPemainLangsungMengejar()
    {
        otak.Tick(0, true, Pemain, false);
        Assert.AreEqual(AngelState.Chase, otak.State);
        Assert.AreEqual(Pemain, otak.Destination);
    }

    [Test]
    public void KehilanganPemainMenujuPosisiTerakhirLaluMencariLaluPatroli()
    {
        otak.Tick(0, true, Pemain, false);
        otak.Tick(1, false, new Vector3(20, 0, 20), false);
        Assert.AreEqual(AngelState.Chase, otak.State);
        Assert.AreEqual(Pemain, otak.Destination, "tidak boleh tahu posisi baru pemain");
        otak.Tick(2, false, Pemain, true);
        Assert.AreEqual(AngelState.Search, otak.State);
        otak.Tick(11.9f, false, Pemain, true);
        Assert.AreEqual(AngelState.Search, otak.State, "mencari minimal 10 detik");
        otak.Tick(17.1f, false, Pemain, true);
        Assert.AreEqual(AngelState.Patrol, otak.State, "mencari maksimal 15 detik");
    }

    [Test]
    public void SuaraMembuatnyaMenyelidiki()
    {
        otak.Tick(0, false, Pemain, false);
        otak.Hear(Suara, 0);
        Assert.AreEqual(AngelState.Investigate, otak.State);
        Assert.AreEqual(Suara, otak.Destination);
        otak.Tick(1, false, Pemain, true);
        Assert.AreEqual(AngelState.Search, otak.State);
    }

    [Test]
    public void SuaraTidakMengalihkanSaatPemainMasihTerlihat()
    {
        otak.Tick(0, true, Pemain, false);
        otak.Hear(Suara, 0.1f);
        Assert.AreEqual(AngelState.Chase, otak.State);
        Assert.AreEqual(Pemain, otak.Destination);
    }

    [Test]
    public void SuaraMengalihkanSetelahPemainHilang()
    {
        otak.Tick(0, true, Pemain, false);
        otak.Tick(1, false, Pemain, true);
        otak.Hear(Suara, 1.5f);
        Assert.AreEqual(AngelState.Investigate, otak.State);
    }

    [Test]
    public void MengamukSelaluMenujuPemainDanMengabaikanSuara()
    {
        otak.EnterRage();
        otak.Tick(0, false, Pemain, false);
        Assert.AreEqual(Pemain, otak.Destination);
        otak.Hear(Suara, 1);
        otak.Tick(1, false, Suara * 2, true);
        Assert.AreEqual(AngelState.Rage, otak.State);
        Assert.AreEqual(Suara * 2, otak.Destination);
    }

    [Test]
    public void ResetKembaliPatroliKecualiSaatMengamuk()
    {
        otak.Tick(0, true, Pemain, false);
        otak.Reset();
        Assert.AreEqual(AngelState.Patrol, otak.State);
        Assert.IsTrue(float.IsNegativeInfinity(otak.LastSeenTime));
        otak.EnterRage();
        otak.Reset();
        Assert.AreEqual(AngelState.Rage, otak.State);
    }

    [Test]
    public void PerubahanKeadaanDiberitahukanSekali()
    {
        var daftar = new List<AngelState>();
        otak.Changed += daftar.Add;
        otak.Tick(0, true, Pemain, false);
        otak.Tick(1, true, Pemain, false);
        CollectionAssert.AreEqual(new[] { AngelState.Chase }, daftar);
    }
}
