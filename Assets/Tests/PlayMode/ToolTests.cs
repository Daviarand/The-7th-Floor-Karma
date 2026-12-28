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
    readonly List<Vector3> jatuh = new List<Vector3>();

    void Catat(Vector3 p) => jatuh.Add(p);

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
        jatuh.Clear();
        yield return null;
    }

    [TearDown]
    public void BerhentiMencatat() => ThrownCoin.Landed -= Catat;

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
        var semua = Object.FindObjectsByType<BatteryItem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Assert.AreEqual(5, semua.Length);
        Assert.AreEqual(5, semua.Select(b => b.GetComponentInParent<Searchable>().Room).Distinct().Count(), "baterai menumpuk di satu ruangan");
        var kunci = Builder.KeysLeft;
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
    public IEnumerator KoinYangMelesetHilangTanpaMemancingAngel()
    {
        yield return SiapkanAlat();
        var (p, arah) = Lurus(3);
        // Pemain dan Angel sama-sama membelakangi; koin jatuh di dekat kaki pemain.
        Letakkan(p + arah * 8, arah, p, arah);
        interactor.view.localRotation = Quaternion.Euler(80, 0, 0);
        RunSession.Current.TakeCoin();
        ThrownCoin.Landed += Catat;
        // Ia masih boleh melihat pemain secara kebetulan; yang tidak boleh adalah menyelidiki bunyi koin.
        bool terpancing = false;
        angel.StateChanged += s => terpancing |= s == AngelState.Investigate;
        angel.BeginHunt();
        Assert.IsTrue(pelempar.Throw());
        Assert.AreEqual(0, RunSession.Current.Coins);
        yield return new WaitForSeconds(0.9f);
        Assert.AreEqual(1, jatuh.Count);
        Assert.IsFalse(terpancing, "koin tidak lagi memancingnya");
        Assert.AreEqual(0f, angel.Slowness, "koinnya tidak kena");
        angel.StopHunt();
        yield return new WaitForSeconds(4.2f);
        Assert.IsEmpty(Object.FindObjectsByType<ThrownCoin>(FindObjectsSortMode.None));
        Assert.IsFalse(pelempar.Throw(), "koin sudah habis");
        Assert.AreEqual(0, RunSession.Current.Coins);
        Assert.AreEqual("Tidak ada koin untuk dilempar", ui.messageText.text);
    }

    [UnityTest]
    public IEnumerator KoinYangKenaMemperlambatAngelSaatIaBergerak()
    {
        yield return SiapkanAlat();
        var (p, arah) = Lurus(3);
        Letakkan(p + arah * 8, -arah, p, arah);
        RunSession.Current.TakeCoin();
        int kena = 0;
        angel.Slowed += () => kena++;
        angel.BeginHunt();
        Assert.IsTrue(pelempar.BeginAim());
        Assert.IsTrue(pelempar.OnTarget, "bidikan tidak menandai Angel");
        pelempar.Cancel();
        Assert.IsTrue(pelempar.Throw());
        yield return new WaitForSeconds(1f);
        Assert.AreEqual(1, kena);
        Assert.AreEqual(1f, angel.Slowness, 0.001f, "waktunya tidak boleh habis selama ia ditatap");

        // Pemain berpaling: ia mengejar, tetapi pelan.
        interactor.transform.rotation = Quaternion.LookRotation(-arah);
        yield return new WaitForSeconds(0.3f);
        float lambat = 0, mulai = angel.DistanceToPlayer;
        yield return new WaitForSeconds(0.8f);
        lambat = (mulai - angel.DistanceToPlayer) / 0.8f;
        Assert.That(lambat, Is.InRange(1.2f, 2.2f), "kecepatan saat terkena koin");
        Assert.Less(angel.Slowness, 1f);
        Assert.Less(lambat, 3.5f, "harus kalah dari pemain yang berjalan");
        angel.StopHunt();
    }

    [UnityTest]
    public IEnumerator KoinJatuhDiTandaBidikan()
    {
        yield return SiapkanAlat();
        var (p, arah) = Lurus(3);
        // Angel disingkirkan supaya tidak menghalangi lintasan.
        Letakkan(Builder.FarPointFrom(p + Vector3.up * 1.7f), arah, p, arah);
        for (int i = 0; i < 4; i++) RunSession.Current.TakeCoin();
        ThrownCoin.Landed += Catat;
        // Menunduk, lurus, sedikit naik, dan naik sampai memantul di plafon.
        foreach (var sudut in new[] { 35f, 0f, -12f, -35f })
        {
            jatuh.Clear();
            interactor.view.localRotation = Quaternion.Euler(sudut, 0, 0);
            Assert.IsTrue(pelempar.BeginAim());
            var tanda = pelempar.PredictedLanding;
            pelempar.Cancel();
            Assert.IsTrue(pelempar.Throw());
            for (float t = 0; t < 3f && jatuh.Count == 0; t += Time.deltaTime) yield return null;
            Assert.AreEqual(1, jatuh.Count, $"sudut {sudut}");
            Assert.Less(Vector3.Distance(tanda, jatuh[0]), 0.45f, $"sudut {sudut}: tanda {tanda}, jatuh {jatuh[0]}");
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
        ThrownCoin.Landed += Catat;
        foreach (var sudut in new[] { 0f, -80f, -45f })
        {
            interactor.view.localRotation = Quaternion.Euler(sudut, 0, 0);
            Assert.IsTrue(pelempar.Throw());
            yield return new WaitForSeconds(0.3f);
        }
        yield return new WaitForSeconds(1.5f);
        Assert.AreEqual(3, jatuh.Count);
        foreach (var s in jatuh)
        {
            Assert.Less(Vector3.Dot(s - tengah, arah), 0.1f, "koin tembus dinding");
            Assert.Less(s.y, 3f);
        }
    }
}
