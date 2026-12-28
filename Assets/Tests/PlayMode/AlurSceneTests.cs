using System.Collections;
using System.Linq;
using NUnit.Framework;
using SeventhFloor;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>Perpindahan antar-scene: menu, intro, permainan, outro, lalu putaran berikutnya.</summary>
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
        PlayerPrefs.DeleteKey("LoopCount");
        var kosong = SceneManager.CreateScene("Kosong " + System.Guid.NewGuid());
        var lama = SceneManager.GetActiveScene();
        SceneManager.SetActiveScene(kosong);
        yield return SceneManager.UnloadSceneAsync(lama);
    }

    [UnityTest]
    public IEnumerator MulaiMemilihKesulitanLaluIntroLaluPermainanBaru()
    {
        AudioListener.volume = 0f;
        PlayerPrefs.SetInt("LoopCount", 2);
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
        Assert.AreEqual(0, PlayerPrefs.GetInt("LoopCount"));
        Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Single(m => m.GetType().Name == "CutsceneManager").SendMessage("MulaiGameplay");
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
    public IEnumerator OutroBisaDilewatiDanPutaranBertambahSekali()
    {
        AudioListener.volume = 0f;
        RunSession.NewGame(23);
        PlayerPrefs.SetInt("LoopCount", 0);
        yield return SceneManager.LoadSceneAsync("OutroCutscene");
        yield return new WaitForSeconds(1f);
        var lewati = Object.FindFirstObjectByType<CutsceneSkip>();
        lewati.Skip();
        lewati.Skip();
        yield return TungguScene("MainScene", 8f);
        Assert.AreEqual(1, PlayerPrefs.GetInt("LoopCount"));
    }

    [UnityTest]
    public IEnumerator OutroMelanjutkanKePutaranKedua()
    {
        AudioListener.volume = 0f;
        RunSession.NewGame(23);
        PlayerPrefs.SetInt("LoopCount", 0);
        yield return SceneManager.LoadSceneAsync("OutroCutscene");
        Time.timeScale = 20f;
        yield return TungguScene("MainScene", 20f);
        Assert.AreEqual(1, PlayerPrefs.GetInt("LoopCount"));
        float akhir = Time.realtimeSinceStartup + 10f;
        while (!Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Any(t => t.text.Contains("Kenapa aku kembali")))
        {
            Assert.Less(Time.realtimeSinceStartup, akhir, "cerita putaran kedua tidak tampil");
            yield return null;
        }
    }
}
