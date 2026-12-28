using NUnit.Framework;
using SeventhFloor;
using UnityEngine;

public class ToolRulesTests
{
    [TestCase(false, 99f, 1, true, false, TestName = "Loker pertama aman jika tidak terlihat")]
    [TestCase(false, 99f, 2, true, false, TestName = "Loker kedua kali masih aman")]
    [TestCase(false, 99f, 3, true, true, TestName = "Loker ketiga kali ditemukan saat diburu")]
    [TestCase(false, 99f, 3, false, false, TestName = "Loker ketiga kali aman jika Angel hanya patroli")]
    [TestCase(false, 1.9f, 1, true, true, TestName = "Terlihat dua detik terakhir ditemukan")]
    [TestCase(false, 2.1f, 1, true, false, TestName = "Terlihat lebih dari dua detik lalu aman")]
    [TestCase(true, 99f, 1, false, true, TestName = "Mengamuk selalu menemukan")]
    public void AturanLoker(bool mengamuk, float detik, int pemakaian, bool memburu, bool hasil) =>
        Assert.AreEqual(hasil, LockerRules.Finds(mengamuk, detik, pemakaian, memburu));

    [Test]
    public void BateraiHabisDalamTigaMenit()
    {
        var b = new Battery();
        b.Drain(143);
        Assert.IsFalse(b.Low);
        b.Drain(2);
        Assert.IsTrue(b.Low);
        Assert.IsFalse(b.Empty);
        b.Drain(500);
        Assert.IsTrue(b.Empty);
        Assert.AreEqual(0f, b.Charge);
    }

    [Test]
    public void BateraiTidakMelebihiPenuh()
    {
        var b = new Battery();
        b.Drain(18);
        b.Add(0.5f);
        Assert.AreEqual(1f, b.Charge);
        b.Drain(500);
        b.Add(0.5f);
        Assert.AreEqual(0.5f, b.Charge, 0.001f);
        Assert.IsFalse(b.Empty);
    }

    [Test]
    public void SuaraMembawaPosisiDanJangkauan()
    {
        Vector3 posisi = default; float jangkauan = 0;
        void Dengar(Vector3 p, float r) { posisi = p; jangkauan = r; }
        Noise.Emitted += Dengar;
        Noise.Emit(Vector3.one, 12f);
        Noise.Emitted -= Dengar;
        Assert.AreEqual(Vector3.one, posisi);
        Assert.AreEqual(12f, jangkauan);
    }

    [Test]
    public void PengaturanTersimpanDanDibatasi()
    {
        float volume = GameSettings.Volume, mouse = GameSettings.Mouse;
        try
        {
            GameSettings.Volume = 0.4f;
            GameSettings.Mouse = 9f;
            Assert.AreEqual(0.4f, UnityEngine.PlayerPrefs.GetFloat("Volume"), 0.001f);
            Assert.AreEqual(0.4f, UnityEngine.AudioListener.volume, 0.001f);
            Assert.AreEqual(3f, GameSettings.Mouse, 0.001f);
            Assert.AreEqual(3f, UnityEngine.PlayerPrefs.GetFloat("KepekaanMouse"), 0.001f);
        }
        finally
        {
            GameSettings.Volume = volume;
            GameSettings.Mouse = mouse;
        }
    }

    [Test]
    public void KoinTidakBisaNegatif()
    {
        var s = new RunState();
        Assert.IsFalse(s.UseCoin());
        s.TakeCoin();
        Assert.IsTrue(s.UseCoin());
        Assert.IsFalse(s.UseCoin());
        Assert.AreEqual(0, s.Coins);
    }
}
