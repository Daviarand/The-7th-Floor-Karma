using NUnit.Framework;
using SeventhFloor;

public class RunStateTests
{
    static RunState DenganKunci(int n)
    {
        var s = new RunState();
        for (int i = 0; i < n; i++) s.TakeKey();
        return s;
    }

    [Test]
    public void LiftTerbukaTepatSekaliDiKunciKetiga()
    {
        var s = new RunState();
        int terbuka = 0;
        s.LiftOpened += () => terbuka++;
        s.TakeKey(); s.TakeKey();
        Assert.IsFalse(s.LiftOpen);
        s.TakeKey(); s.TakeKey();
        Assert.IsTrue(s.LiftOpen);
        Assert.AreEqual(1, terbuka);
        Assert.AreEqual(3, s.Keys);
    }

    [Test]
    public void LiftTidakBisaDipakaiSebelumTigaKunci()
    {
        var s = DenganKunci(2);
        Assert.IsFalse(s.TryFinish());
        Assert.IsFalse(s.IsOver);
    }

    [Test]
    public void KebalTigaDetikSetelahTerkena()
    {
        var s = new RunState();
        Assert.IsTrue(s.LoseLife(10f));
        Assert.IsFalse(s.LoseLife(12.9f));
        Assert.IsTrue(s.LoseLife(13.1f));
        Assert.AreEqual(1, s.Lives);
    }

    [Test]
    public void MatiSaatNyawaHabis()
    {
        var s = new RunState();
        int mati = 0, terakhir = -1;
        s.Died += () => mati++;
        s.LifeLost += n => terakhir = n;
        s.LoseLife(0); s.LoseLife(10); s.LoseLife(20); s.LoseLife(30);
        Assert.AreEqual(1, mati);
        Assert.AreEqual(0, terakhir);
        Assert.IsTrue(s.IsOver);
    }

    [Test]
    public void SelesaiLaluTerkenaTetapSelesai()
    {
        var s = DenganKunci(3);
        int selesai = 0;
        s.Finished += () => selesai++;
        Assert.IsTrue(s.TryFinish());
        Assert.IsFalse(s.TryFinish());
        Assert.IsFalse(s.LoseLife(5));
        Assert.AreEqual(1, selesai);
        Assert.AreEqual(3, s.Lives);
    }

    [Test]
    public void MatiLaluMasukLiftTetapMati()
    {
        var s = DenganKunci(3);
        bool selesai = false;
        s.Finished += () => selesai = true;
        s.LoseLife(0); s.LoseLife(10); s.LoseLife(20);
        Assert.IsFalse(s.TryFinish());
        Assert.IsFalse(selesai);
    }

    [Test]
    public void KoinDihitung()
    {
        var s = new RunState();
        int terakhir = 0;
        s.CoinTaken += n => terakhir = n;
        s.TakeCoin(); s.TakeCoin();
        Assert.AreEqual(2, s.Coins);
        Assert.AreEqual(2, terakhir);
    }

    [Test]
    public void RetryMempertahankanDenahDanMengacakKunci()
    {
        RunSession.NewGame(99);
        RunSession.BeginRun();
        RunSession.Current.TakeKey();
        int kunciAwal = RunSession.KeySeed;
        RunSession.Retry();
        RunSession.BeginRun();
        Assert.AreEqual(99, RunSession.Seed);
        Assert.AreEqual(1, RunSession.Attempt);
        Assert.AreNotEqual(kunciAwal, RunSession.KeySeed);
        Assert.AreEqual(0, RunSession.Current.Keys);
        RunSession.NewGame(5);
        Assert.AreEqual(0, RunSession.Attempt);
    }
}
