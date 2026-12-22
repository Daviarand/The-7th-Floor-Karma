using System.Collections;
using System.Linq;
using NUnit.Framework;
using SeventhFloor;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

public class InteractionTests : FloorTestBase
{
    PlayerInteractor interactor;
    NotificationUI ui;

    IEnumerator SiapkanPemain()
    {
        Builder.Build(1, 1);
        var player = new GameObject("Pemain Uji") { tag = "Player" };
        var cc = player.AddComponent<CharacterController>();
        cc.radius = 0.35f;
        cc.height = 1.8f;
        var cam = new GameObject("Kamera").AddComponent<Camera>();
        cam.transform.SetParent(player.transform, false);
        cam.transform.localPosition = Vector3.up * 0.6f;
        interactor = player.AddComponent<PlayerInteractor>();
        interactor.view = cam.transform;

        ui = new GameObject("UI Uji").AddComponent<NotificationUI>();
        ui.messageText = new GameObject("Pesan").AddComponent<TextMeshProUGUI>();
        ui.objectiveText = new GameObject("Tujuan").AddComponent<TextMeshProUGUI>();
        ui.promptText = new GameObject("Petunjuk").AddComponent<TextMeshProUGUI>();
        yield return null;
    }

    /// <summary>Berdiri di depan benda dan menatapnya.</summary>
    IEnumerator Tatap(Vector3 target, Vector3 dari)
    {
        interactor.GetComponent<CharacterController>().enabled = false;
        interactor.transform.position = dari - Vector3.up * 0.6f;
        interactor.view.LookAt(target);
        Physics.SyncTransforms();
        yield return null;
        yield return null;
    }

    KeyItem Kunci() => Object.FindObjectsByType<KeyItem>(FindObjectsSortMode.None).First();
    LiftExit Lift() => Object.FindObjectsByType<LiftExit>(FindObjectsSortMode.None).Single();

    IEnumerator TatapLift()
    {
        var t = Lift().transform;
        yield return Tatap(t.position + Vector3.up * 1.2f, t.position - t.forward * 1.5f + Vector3.up * 1.6f);
    }

    [UnityTest]
    public IEnumerator KunciDitekanBerkaliKaliDihitungSekali()
    {
        yield return SiapkanPemain();
        var kunci = Kunci();
        yield return Tatap(kunci.transform.position, kunci.transform.position + new Vector3(0.1f, 0.9f, 0.1f));
        Assert.AreEqual("E - Ambil kunci", ui.promptText.text);
        Assert.IsTrue(interactor.TryInteract());
        interactor.TryInteract();
        kunci.Interact();
        Assert.AreEqual(1, RunSession.Current.Keys);
        yield return null;
        Assert.IsTrue(kunci == null, "kunci harus hilang setelah diambil");
    }

    [UnityTest]
    public IEnumerator TidakBisaInteraksiSaatPauseAtauMati()
    {
        yield return SiapkanPemain();
        var kunci = Kunci();
        yield return Tatap(kunci.transform.position, kunci.transform.position + new Vector3(0.1f, 0.9f, 0.1f));
        Time.timeScale = 0f;
        Assert.IsFalse(interactor.TryInteract());
        Time.timeScale = 1f;
        for (int i = 0; i < 3; i++) RunSession.Current.LoseLife(i * 10);
        Assert.IsFalse(interactor.TryInteract());
        Assert.AreEqual(0, RunSession.Current.Keys);
    }

    [UnityTest]
    public IEnumerator LiftMenolakSebelumTigaKunciDanMemberiPesan()
    {
        yield return SiapkanPemain();
        yield return TatapLift();
        Assert.IsTrue(interactor.TryInteract());
        yield return null;
        Assert.AreEqual("Lift terkunci. Kunci: 0/3", ui.messageText.text);
        Assert.IsFalse(RunSession.Current.IsOver);
    }

    [UnityTest]
    public IEnumerator LiftTerbukaDanMenyelesaikanPutaran()
    {
        yield return SiapkanPemain();
        bool selesai = false;
        RunSession.Current.Finished += () => selesai = true;
        for (int i = 0; i < 3; i++) RunSession.Current.TakeKey();
        yield return TatapLift();
        Assert.AreEqual("E - Masuk lift", ui.promptText.text);
        Assert.IsTrue(interactor.TryInteract());
        Assert.IsTrue(selesai);
    }

    [UnityTest]
    public IEnumerator LampuLiftMengikutiJumlahKunci()
    {
        yield return SiapkanPemain();
        Assert.AreEqual(0, Lift().GreenLamps);
        RunSession.Current.TakeKey();
        Assert.AreEqual(1, Lift().GreenLamps);
        RunSession.Current.TakeKey();
        RunSession.Current.TakeKey();
        Assert.AreEqual(3, Lift().GreenLamps);
    }

    [UnityTest]
    public IEnumerator DuaPesanBeruntunKeduanyaTampil()
    {
        yield return SiapkanPemain();
        ui.Show("Pertama", 0.2f);
        ui.Show("Kedua", 0.2f);
        yield return null;
        Assert.AreEqual("Pertama", ui.messageText.text);
        yield return new WaitForSeconds(0.3f);
        Assert.AreEqual("Kedua", ui.messageText.text);
        yield return new WaitForSeconds(0.3f);
        Assert.AreEqual("", ui.messageText.text);
    }

    [UnityTest]
    public IEnumerator PesanMendesakLangsungTampilLaluAntreanBerlanjut()
    {
        yield return SiapkanPemain();
        ui.Show("Biasa", 5f);
        ui.Show("Berikutnya", 5f);
        yield return null;
        ui.ShowNow("Mendesak", 0.2f);
        Assert.AreEqual("Mendesak", ui.messageText.text);
        yield return new WaitForSeconds(0.3f);
        Assert.AreEqual("Berikutnya", ui.messageText.text);
        ui.Clear();
        Assert.AreEqual("", ui.messageText.text);
    }

    [UnityTest]
    public IEnumerator PintuTidakMenjebakPemain()
    {
        yield return SiapkanPemain();
        var pintu = Object.FindObjectsByType<Door>(FindObjectsSortMode.None).First();
        pintu.Open();
        yield return new WaitForSeconds(pintu.duration + 0.1f);
        Assert.IsTrue(pintu.IsOpen);

        var cc = interactor.GetComponent<CharacterController>();
        cc.enabled = false;
        cc.transform.position = pintu.transform.position + Vector3.up * 1f;
        cc.enabled = true;
        pintu.Close();
        yield return new WaitForSeconds(pintu.duration + 0.1f);

        var arah = pintu.transform.forward;
        for (int i = 0; i < 40; i++) { cc.Move(arah * 0.05f); yield return null; }
        Assert.Greater(Vector3.Dot(cc.transform.position - pintu.transform.position, arah), 1f, "pemain terjebak di ambang pintu");
    }

    [UnityTest]
    public IEnumerator PintuTertutupMenghalangiPemain()
    {
        yield return SiapkanPemain();
        var pintu = Object.FindObjectsByType<Door>(FindObjectsSortMode.None).First();
        var arah = pintu.transform.forward;
        var cc = interactor.GetComponent<CharacterController>();
        cc.enabled = false;
        cc.transform.position = pintu.transform.position - arah * 1.2f + Vector3.up;
        cc.enabled = true;
        for (int i = 0; i < 60; i++) { cc.Move(arah * 0.05f); yield return null; }
        Assert.Less(Vector3.Dot(cc.transform.position - pintu.transform.position, arah), 0f);
    }

    [UnityTest]
    public IEnumerator KoinDiambilDenganDisentuh()
    {
        yield return SiapkanPemain();
        var koin = Object.FindObjectsByType<CoinItem>(FindObjectsSortMode.None).First();
        var cc = interactor.GetComponent<CharacterController>();
        cc.enabled = false;
        cc.transform.position = koin.transform.position + Vector3.up;
        cc.enabled = true;
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        yield return null;
        Assert.AreEqual(1, RunSession.Current.Coins);
        Assert.IsTrue(koin == null);
    }
}
