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
        PlayerPrefs.DeleteKey("LoopCount");
        var kosong = SceneManager.CreateScene("Kosong " + System.Guid.NewGuid());
        var lama = SceneManager.GetActiveScene();
        SceneManager.SetActiveScene(kosong);
        yield return SceneManager.UnloadSceneAsync(lama);
    }

    [UnityTest]
    public IEnumerator TombolPlayMembukaIntroLaluPermainanBaru()
    {
        AudioListener.volume = 0f;
        PlayerPrefs.SetInt("LoopCount", 2);
        yield return SceneManager.LoadSceneAsync("MainMenuScene");
        yield return null;
        Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b => b.name == "PlayButton").onClick.Invoke();
        int denah = RunSession.Seed;
        yield return TungguScene("IntroCutscene", 15f);
        Assert.AreEqual(0, PlayerPrefs.GetInt("LoopCount"));
        Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Single(m => m.GetType().Name == "CutsceneManager").SendMessage("MulaiGameplay");
        Time.timeScale = 10f;
        yield return TungguScene("MainScene", 15f);
        Assert.AreEqual(denah, RunSession.Seed);
        Assert.AreEqual(0, RunSession.Attempt);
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
