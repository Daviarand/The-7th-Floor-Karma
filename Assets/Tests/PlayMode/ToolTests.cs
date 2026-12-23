using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SeventhFloor;
using UnityEngine;
using UnityEngine.TestTools;

public class ToolTests : AngelTestBase
{
    Flashlight senter;
    CoinThrower pelempar;
    readonly List<(Vector3 posisi, float jangkauan)> suara = new List<(Vector3, float)>();

    void Catat(Vector3 p, float r) => suara.Add((p, r));

    IEnumerator SiapkanAlat()
    {
        yield return Siapkan();
        senter = interactor.gameObject.AddComponent<Flashlight>();
        senter.lamp = new GameObject("Senter").AddComponent<Light>();
        senter.lamp.type = LightType.Spot;
        senter.lamp.transform.SetParent(interactor.view, false);
        pelempar = interactor.gameObject.AddComponent<CoinThrower>();
        pelempar.view = interactor.view;
#if UNITY_EDITOR
        pelempar.coinPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<ThrownCoin>("Assets/Prefabs/Floor7/Koin Lempar.prefab");
#endif
        Assert.IsNotNull(pelempar.coinPrefab);
        suara.Clear();
        yield return null;
    }

    [TearDown]
    public void BerhentiMencatat() => Noise.Emitted -= Catat;

    [UnityTest]
    public IEnumerator SenterMenyalaLemahLaluMenyisakanCahayaRedup()
    {
        yield return SiapkanAlat();
        Assert.IsFalse(senter.lamp.enabled);
        senter.Toggle();
        yield return null;
        Assert.IsTrue(senter.lamp.enabled);
        float terang = senter.lamp.intensity;
        senter.Battery.Drain(150);
        yield return null;
        Assert.AreEqual("Baterai senter lemah", ui.messageText.text);
        senter.Battery.Drain(150);
        yield return null;
        Assert.AreEqual("Senter mati. Cari baterai", ui.messageText.text);
        Assert.IsTrue(senter.lamp.enabled, "pemain tidak boleh buta total");
        Assert.Less(senter.lamp.intensity, terang * 0.2f);
        senter.Toggle();
        yield return null;
        Assert.IsFalse(senter.lamp.enabled);
    }

    [UnityTest]
    public IEnumerator BateraiTersebarDanMengisiSenter()
    {
        yield return SiapkanAlat();
        var semua = Object.FindObjectsByType<BatteryItem>(FindObjectsSortMode.None);
        Assert.AreEqual(5, semua.Length);
        var kunci = Object.FindObjectsByType<KeyItem>(FindObjectsSortMode.None);
        Assert.IsFalse(semua.Any(b => kunci.Any(k => Vector3.Distance(b.transform.position, k.transform.position) < 0.3f)), "baterai menumpuk dengan kunci");
        semua[0].Interact();
        yield return null;
        Assert.IsFalse(semua[0] == null, "baterai terbuang padahal senter penuh");
        senter.Battery.Drain(180);
        semua[0].Interact();
        semua[0].Interact();
        Assert.AreEqual(0.5f, senter.Battery.Charge, 0.01f);
    }

    [UnityTest]
    public IEnumerator SenterIkutPadam()
    {
        yield return SiapkanAlat();
        senter.Toggle();
        Builder.GetComponent<BlackoutDirector>().Trigger(0.05f, 0.4f);
        yield return new WaitForSeconds(0.25f);
        Assert.IsTrue(BlackoutDirector.IsDark);
        Assert.IsFalse(senter.lamp.enabled);
        yield return new WaitForSeconds(0.4f);
        Assert.IsTrue(senter.lamp.enabled);
    }

    [UnityTest]
    public IEnumerator KoinDilemparBerbunyiSekaliLaluHilangDanMemancingAngel()
    {
        yield return SiapkanAlat();
        var (p, arah) = Lurus(3);
        // Pemain dan Angel sama-sama membelakangi, jadi hanya bunyi yang bisa memancingnya.
        Letakkan(p + arah * 8, arah, p, arah);
        interactor.view.localRotation = Quaternion.Euler(15, 0, 0);
        RunSession.Current.TakeCoin();
        Noise.Emitted += Catat;
        Assert.IsTrue(pelempar.Throw());
        Assert.AreEqual(0, RunSession.Current.Coins);
        yield return new WaitForSeconds(0.9f);
        Assert.AreEqual(1, suara.Count);
        Assert.AreEqual(Noise.Coin, suara[0].jangkauan);
        angel.BeginHunt();
        interactor.transform.rotation = Quaternion.LookRotation(-arah);
        Noise.Emit(suara[0].posisi, Noise.Coin);
        Assert.AreEqual(AngelState.Investigate, angel.State);
        yield return new WaitForSeconds(4.2f);
        Assert.IsEmpty(Object.FindObjectsByType<ThrownCoin>(FindObjectsSortMode.None));
        Assert.IsFalse(pelempar.Throw(), "koin sudah habis");
        Assert.AreEqual(0, RunSession.Current.Coins);
        Assert.AreEqual("Tidak ada koin untuk dilempar", ui.messageText.text);
    }

    [UnityTest]
    public IEnumerator KoinJatuhDiTandaBidikan()
    {
        yield return SiapkanAlat();
        var (p, arah) = Lurus(3);
        Letakkan(p + arah * 8, arah, p, arah);
        for (int i = 0; i < 4; i++) RunSession.Current.TakeCoin();
        Noise.Emitted += Catat;
        // Menunduk, lurus, sedikit naik, dan naik sampai memantul di plafon.
        foreach (var sudut in new[] { 35f, 0f, -12f, -35f })
        {
            suara.Clear();
            interactor.view.localRotation = Quaternion.Euler(sudut, 0, 0);
            Assert.IsTrue(pelempar.BeginAim());
            var tanda = pelempar.PredictedLanding;
            pelempar.Cancel();
            Assert.IsTrue(pelempar.Throw());
            for (float t = 0; t < 3f && suara.Count == 0; t += Time.deltaTime) yield return null;
            Assert.AreEqual(1, suara.Count, $"sudut {sudut}");
            Assert.Less(Vector3.Distance(tanda, suara[0].posisi), 0.45f, $"sudut {sudut}: tanda {tanda}, jatuh {suara[0].posisi}");
        }
    }

    [UnityTest]
    public IEnumerator BatalMembidikTidakMemakaiKoin()
    {
        yield return SiapkanAlat();
        Assert.IsFalse(pelempar.BeginAim(), "membidik tanpa koin");
        RunSession.Current.TakeCoin();
        Assert.IsTrue(pelempar.BeginAim());
        Assert.IsTrue(pelempar.Aiming);
        pelempar.Cancel();
        yield return null;
        yield return null;
        Assert.IsFalse(pelempar.Aiming);
        Assert.AreEqual(1, RunSession.Current.Coins);
        Assert.IsEmpty(Object.FindObjectsByType<ThrownCoin>(FindObjectsSortMode.None));
    }

    [UnityTest]
    public IEnumerator KoinTidakMenembusDindingAtauPlafon()
    {
        yield return SiapkanAlat();
        var (tengah, arah) = Sisi(EdgeType.Wall);
        Letakkan(Builder.AngelSpawn, arah, tengah - arah * 0.5f, arah);
        for (int i = 0; i < 3; i++) RunSession.Current.TakeCoin();
        Noise.Emitted += Catat;
        foreach (var sudut in new[] { 0f, -80f, -45f })
        {
            interactor.view.localRotation = Quaternion.Euler(sudut, 0, 0);
            Assert.IsTrue(pelempar.Throw());
            yield return new WaitForSeconds(0.3f);
        }
        yield return new WaitForSeconds(1.5f);
        Assert.AreEqual(3, suara.Count);
        foreach (var s in suara)
        {
            Assert.Less(Vector3.Dot(s.posisi - tengah, arah), 0.1f, "koin tembus dinding");
            Assert.Less(s.posisi.y, 3f);
        }
    }
}
