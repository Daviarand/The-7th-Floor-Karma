using System.Collections;
using System.Linq;
using NUnit.Framework;
using SeventhFloor;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>Perpindahan antar-scene: menu, intro, permainan, tiga putaran cerita, ending, lalu kembali ke menu.</summary>
public class AlurSceneTests
{
    static IEnumerator TungguScene(string nama, float batas)
    {
        float akhir = Time.realtimeSinceStartup + batas;
        while (SceneManager.GetActiveScene().name != nama)
        {
            Assert.Less(Time.realtimeSinceStartup, akhir, nama + " tidak terbuka");
            yield return null;
        }
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator Bersihkan()
    {
        Time.timeScale = 1f;
        AudioListener.volume = 1f;
        DevMode.End();
        JagaSimpanan.Bersihkan();
        var kosong = SceneManager.CreateScene("Kosong " + System.Guid.NewGuid());
        var lama = SceneManager.GetActiveScene();
        SceneManager.SetActiveScene(kosong);
        yield return SceneManager.UnloadSceneAsync(lama);
    }

    [UnityTest]
    public IEnumerator MulaiMemilihKesulitanLaluIntroLaluPermainanBaru()
    {
        AudioListener.volume = 0f;
        RunSession.NewGame(5);
        RunSession.Retry(escaped: true);
        yield return SceneManager.LoadSceneAsync("MainMenuScene");
        yield return null;
        Tombol("PlayButton").onClick.Invoke();
        Assert.IsNull(Tombol("PlayButton"), "menu utama masih terlihat");
        Tombol("HardButton").onClick.Invoke();
        // Klik kedua sebelum pindah tidak mengubah pilihan.
        Tombol("EasyButton").onClick.Invoke();
        int denah = RunSession.Seed;
        Assert.AreEqual(Difficulty.Hard, RunSession.Difficulty);
        Assert.IsFalse(DevMode.Active);
        yield return TungguScene("IntroCutscene", 15f);
        Assert.AreEqual(0, RunSession.Loop);
        Object.FindFirstObjectByType<CutsceneSkip>().Skip();
        Time.timeScale = 10f;
        yield return TungguScene("MainScene", 15f);
        Assert.AreEqual(denah, RunSession.Seed);
        Assert.AreEqual(0, RunSession.Attempt);
        Assert.AreEqual(2, RunSession.Current.Lives);
        Assert.IsNull(Object.FindFirstObjectByType<DevPanel>(), "panel developer bocor ke permainan biasa");
    }

    static Button Tombol(string nama) => Object.FindObjectsByType<Button>(FindObjectsSortMode.None).SingleOrDefault(b => b.name == nama);

    [UnityTest]
    public IEnumerator DeveloperLangsungBermainTanpaCutscene()
    {
        AudioListener.volume = 0f;
        yield return SceneManager.LoadSceneAsync("MainMenuScene");
        yield return null;
        Tombol("DeveloperButton").onClick.Invoke();
        Tombol("MediumButton").onClick.Invoke();
        while (SceneManager.GetActiveScene().name == "MainMenuScene") yield return null;
        Assert.AreEqual("MainScene", SceneManager.GetActiveScene().name, "cutscene tidak dilewati");
        yield return null;
        yield return null;
        var panel = Object.FindFirstObjectByType<DevPanel>();
        Assert.IsNotNull(panel);
        var lantai = FloorBuilder.Instance;
        var pemain = Object.FindFirstObjectByType<PlayerMovement>();
        DevMode.Invincible = DevMode.Endless = true;
        yield return null;
        Assert.IsFalse(RunSession.Current.LoseLife(1000f));
        Assert.IsTrue(RunSession.Current.UseCoin());
        Assert.IsTrue(RunSession.Current.UseCoin());
        panel.GoToKey();
        Assert.Less(lantai.KeysLeft.Min(k => Vector3.Distance(k.GetComponentInParent<Searchable>().transform.position, pemain.transform.position)), 3f);
        panel.GoTo(RoomType.Dapur);
        yield return null;
        yield return null;
        Assert.AreEqual(RoomType.Dapur, RoomScout.Instance.Current);
        panel.TakeKey();
        Assert.AreEqual(1, RunSession.Current.Keys);
        panel.Toggle();
        yield return null;
        Assert.IsFalse(pemain.enabled);
        panel.Toggle();
        Assert.IsTrue(pemain.enabled);

        // Permainan biasa berikutnya bersih lagi.
        yield return SceneManager.LoadSceneAsync("MainMenuScene");
        yield return null;
        Tombol("PlayButton").onClick.Invoke();
        Tombol("MediumButton").onClick.Invoke();
        Assert.IsFalse(DevMode.Active || DevMode.Invincible || DevMode.Endless);
    }

    [UnityTest]
    public IEnumerator IntroBisaDilewatiKapanSaja([Values(0.3f, 2f)] float saat)
    {
        AudioListener.volume = 0f;
        RunSession.NewGame(23);
        yield return SceneManager.LoadSceneAsync("IntroCutscene");
        yield return new WaitForSeconds(saat);
        var lewati = Object.FindFirstObjectByType<CutsceneSkip>();
        Assert.Greater(lewati.hint.alpha, 0f, "petunjuk tidak tampil");
        lewati.Skip();
        lewati.Skip();
        yield return TungguScene("MainScene", 8f);
    }

    [UnityTest]
    public IEnumerator IntroBerjalanSendiriSampaiPermainan()
    {
        AudioListener.volume = 0f;
        RunSession.NewGame(23);
        yield return SceneManager.LoadSceneAsync("IntroCutscene");
        Time.timeScale = 12f;
        var adegan = new System.Collections.Generic.List<string>();
        float akhir = Time.realtimeSinceStartup + 40f;
        while (SceneManager.GetActiveScene().name == "IntroCutscene")
        {
            Assert.Less(Time.realtimeSinceStartup, akhir, "intro macet");
            var kini = CutsceneDirector.Current;
            if (kini != null && kini.Moment != "" && adegan.LastOrDefault() != kini.Moment) adegan.Add(kini.Moment);
            yield return null;
        }
        CollectionAssert.AreEqual(new[] { "kamar", "meja", "dinding", "lantai", "lorong", "tombol", "lift", "angka" }, adegan);
        Assert.AreEqual("MainScene", SceneManager.GetActiveScene().name);
    }

    /// <summary>Mengambil semua kunci lalu masuk lift.</summary>
    static IEnumerator Lolos()
    {
        yield return null;
        foreach (var kunci in FloorBuilder.Instance.KeysLeft.ToArray()) kunci.Interact();
        Time.timeScale = 10f;
        Object.FindObjectsByType<LiftExit>(FindObjectsSortMode.None).Single().Interact();
    }

    static IEnumerator Lewati()
    {
        yield return null;
        yield return null;
        Object.FindFirstObjectByType<CutsceneSkip>().Skip();
        Object.FindFirstObjectByType<CutsceneSkip>()?.Skip();
    }

    static bool Tertulis(string isi) => Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Any(t => t.text.Contains(isi));

    static IEnumerator Tunggu(System.Func<bool> syarat, float batas, string pesan)
    {
        float akhir = Time.realtimeSinceStartup + batas;
        while (!syarat())
        {
            Assert.Less(Time.realtimeSinceStartup, akhir, pesan);
            yield return null;
        }
    }

    [UnityTest]
    public IEnumerator TigaPutaranLaluTamatSampaiMenu()
    {
        AudioListener.volume = 0f;
        RunSession.NewGame(31);
        yield return SceneManager.LoadSceneAsync("MainScene");
        for (int putaran = 0; putaran < LoopRules.Count; putaran++)
        {
            yield return null;
            var aturan = LoopRules.For(putaran);
            Assert.AreEqual(putaran, RunSession.Loop);
            Assert.AreEqual(31, RunSession.Seed, "denahnya berganti");
            Assert.AreEqual(aturan.AngelSpeed, AngelAI.Instance.SpeedScale);
            Assert.AreEqual(aturan.Batteries, FloorBuilder.Instance.GetComponentsInChildren<BatteryItem>(true).Length);
            var lampu = FloorBuilder.Instance.GetComponent<LampEffects>().Lamps;
            Assert.AreEqual(aturan.DeadLamps, lampu.Count(l => l.Dead) / (float)lampu.Count, 0.03f);
            Assert.IsFalse(lampu.OrderBy(l => Vector3.Distance(l.transform.position, FloorBuilder.Instance.PlayerSpawn)).First().Dead, "lampu di tempat mulai mati");
            Time.timeScale = 10f;
            AngelAI.Instance.StopHunt();
            // Ceritanya mulai bersamaan dengan pemberitahuan, tetapi lebih dulu selesai.
            if (putaran == 1) yield return Tunggu(() => Tertulis("Kenapa aku kembali"), 12f, "cerita putaran kedua tidak tampil");
            if (putaran > 0) yield return Tunggu(() => Tertulis(aturan.Notice), 12f, "perubahan putaran tidak diberitahukan");
            yield return Lolos();
            if (putaran == LoopRules.Count - 1) break;
            yield return TungguScene("OutroCutscene", 15f);
            yield return Lewati();
            yield return TungguScene("MainScene", 15f);
        }
        yield return TungguScene("EndingScene", 15f);
        Assert.IsTrue(RunSession.StoryDone);
        Assert.IsTrue(SaveGame.Exists, "menutup game saat ending menghilangkan permainannya");
        yield return Lewati();
        var hasil = Object.FindFirstObjectByType<ResultView>();
        yield return Tunggu(() => hasil.Shown, 15f, "hasil tidak tampil");
        Assert.IsTrue(hasil.NewRecord);
        Assert.IsFalse(SaveGame.Exists, "permainan yang sudah tamat masih bisa dilanjutkan");
        yield return Tunggu(() => hasil.nextButton.interactable, 15f, "tombol LANJUT tidak muncul");
        Tombol("NextButton").onClick.Invoke();
        yield return Tunggu(() => hasil.credits.alpha > 0.9f, 10f, "kredit tidak tampil");
        Time.timeScale = 1f;
        Tombol("MenuButton").onClick.Invoke();
        yield return TungguScene("MainMenuScene", 10f);
        Assert.IsNull(Tombol("ContinueButton"));
    }

    [UnityTest]
    public IEnumerator LiftDiAntaraPutaranBerjalanSendiri([Values(1, 2)] int putaran)
    {
        AudioListener.volume = 0f;
        RunSession.NewGame(23);
        for (int i = 0; i < putaran; i++) RunSession.Retry(escaped: true);
        yield return SceneManager.LoadSceneAsync("OutroCutscene");
        var lift = (InterludeDirector)CutsceneDirector.Current;
        Time.timeScale = 10f;
        int terlihat = 0;
        bool sosokTampak = false;
        float akhir = Time.realtimeSinceStartup + 30f;
        while (SceneManager.GetActiveScene().name == "OutroCutscene")
        {
            Assert.Less(Time.realtimeSinceStartup, akhir, "lift macet");
            if (lift != null)
            {
                terlihat = Mathf.Max(terlihat, lift.Sightings);
                sosokTampak |= lift.figure.gameObject.activeInHierarchy;
            }
            yield return null;
        }
        Assert.AreEqual("MainScene", SceneManager.GetActiveScene().name);
        Assert.AreEqual(putaran == 2 ? 3 : 0, terlihat);
        Assert.AreEqual(putaran == 2, sosokTampak);
        Assert.AreEqual(putaran, RunSession.Loop, "putaran bertambah di dalam cutscene");
    }

    /// <summary>Titik kain selendang yang mula-mula paling depan, dihitung dari bentuk tubuh saat ini.</summary>
    static Vector3 Puncak(MotherPose ibu)
    {
        var kain = ibu.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s => s.name.StartsWith("Selendang"));
        var bentuk = new Mesh();
        kain.BakeMesh(bentuk, true);
        var titik = bentuk.vertices.Select(v => ibu.transform.InverseTransformPoint(kain.transform.TransformPoint(v))).ToArray();
        Object.Destroy(bentuk);
        float atas = titik.Max(v => v.y);
        titikDepan ??= Enumerable.Range(0, titik.Length).Where(i => titik[i].y > atas - 0.12f).OrderByDescending(i => titik[i].z).First();
        return titik[titikDepan.Value];
    }
    static int? titikDepan;

    [UnityTest]
    public IEnumerator EndingDimainkanSampaiIbuMenoleh()
    {
        AudioListener.volume = 0f;
        RunSession.NewGame(23);
        for (int i = 0; i < LoopRules.Count; i++) RunSession.Retry(escaped: true);
        yield return SceneManager.LoadSceneAsync("EndingScene");
        var akhir = (EndingDirector)CutsceneDirector.Current;
        titikDepan = null;
        Time.timeScale = 5f;
        yield return Tunggu(() => akhir.Playable, 15f, "pemain tidak pernah bisa bergerak");
        var pemain = akhir.walker;
        var mulai = pemain.transform.position;
        // Yang diam saja diberi tahu harus apa.
        yield return Tunggu(() => Tertulis("Dekati Ibu"), 8f, "tidak ada petunjuk");
        Assert.Less(Vector3.Distance(mulai, pemain.transform.position), 0.1f);
        Assert.IsFalse(akhir.Leaving);
        float batas = Time.realtimeSinceStartup + 20f;
        while (akhir.Playable)
        {
            Assert.Less(Time.realtimeSinceStartup, batas, "pemain tersangkut sebelum sampai ke Ibu");
            var ke = akhir.mother.transform.position - pemain.transform.position;
            ke.y = 0f;
            pemain.transform.rotation = Quaternion.LookRotation(pemain.transform.position.z < -1.8f ? Vector3.forward : ke);
            pemain.Walk(Vector2.up, Time.deltaTime);
            yield return null;
        }
        Assert.Greater(pemain.transform.position.y, -0.1f, "pemain jatuh menembus lantai");
        Vector3 Wajah() => Puncak(akhir.mother);
        var menunduk = Wajah();
        yield return Tunggu(() => akhir.mother.turn > 0.6f, 10f, "Ibu tidak menoleh");
        Assert.Greater(Vector3.Distance(menunduk, Wajah()), 0.03f, "tulangnya berputar tetapi tubuhnya diam");
        Assert.AreEqual(0f, akhir.crying.volume);
        yield return Tunggu(() => akhir.result.Shown, 15f, "hasil tidak tampil");
    }

    [UnityTest]
    public IEnumerator LanjutkanMembukaPercobaanTerakhir()
    {
        AudioListener.volume = 0f;
        RunSession.NewGame(41, Difficulty.Hard);
        RunSession.Retry(escaped: true);
        yield return SceneManager.LoadSceneAsync("MainScene");
        yield return null;
        yield return SceneManager.LoadSceneAsync("MainMenuScene");
        yield return null;
        RunSession.NewGame(1);
        Tombol("ContinueButton").onClick.Invoke();
        yield return TungguScene("MainScene", 10f);
        Assert.AreEqual(41, RunSession.Seed);
        Assert.AreEqual(Difficulty.Hard, RunSession.Difficulty);
        Assert.AreEqual(1, RunSession.Loop);
        Assert.IsFalse(DevMode.Active);
    }

    [UnityTest]
    public IEnumerator TombolLanjutkanHanyaAdaJikaBisaDipakai()
    {
        AudioListener.volume = 0f;
        JagaSimpanan.Bersihkan();
        yield return SceneManager.LoadSceneAsync("MainMenuScene");
        yield return null;
        Assert.IsNull(Tombol("ContinueButton"));
        Tombol("PlayButton").onClick.Invoke();
        Assert.IsFalse(Tertulis("akan diganti"));
        PlayerPrefs.SetString(JagaSimpanan.Kunci, "rusak");
        yield return SceneManager.LoadSceneAsync("MainMenuScene");
        yield return null;
        Tombol("PlayButton").onClick.Invoke();
        Assert.IsTrue(Tertulis("akan diganti"), "pemain tidak tahu simpanannya akan hilang");
        Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Single(m => m.GetType().Name == "MainMenuManager").SendMessage("KembaliKeMenu");
        Tombol("ContinueButton").onClick.Invoke();
        Assert.IsNull(Tombol("ContinueButton"), "simpanan rusak masih ditawarkan");
        Assert.IsNotNull(Tombol("PlayButton"));
        yield return new WaitForSeconds(0.6f);
        Assert.AreEqual("MainMenuScene", SceneManager.GetActiveScene().name);
    }
}
