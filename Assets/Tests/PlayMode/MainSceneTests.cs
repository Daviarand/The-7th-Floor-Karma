using System.Collections;
using System.Linq;
using NUnit.Framework;
using SeventhFloor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class MainSceneTests
{
    static IEnumerator Muat()
    {
        Time.timeScale = 1f;
        yield return SceneManager.LoadSceneAsync("MainScene");
        yield return null;
    }

    static IEnumerator Tunggu(System.Func<bool> syarat, float batas, string pesan)
    {
        float akhir = Time.realtimeSinceStartup + batas;
        while (!syarat())
        {
            Assert.Less(Time.realtimeSinceStartup, akhir, pesan);
            yield return null;
        }
    }

    [UnityTearDown]
    public IEnumerator Bersihkan()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        PlayerPrefs.DeleteKey("LoopCount");
        var kosong = SceneManager.CreateScene("Kosong " + System.Guid.NewGuid());
        var lama = SceneManager.GetActiveScene();
        SceneManager.SetActiveScene(kosong);
        yield return SceneManager.UnloadSceneAsync(lama);
    }

    [UnityTest]
    public IEnumerator SatuPutaranPenuhSampaiOutro()
    {
        RunSession.NewGame(11);
        yield return Muat();
        foreach (var kunci in Object.FindObjectsByType<KeyItem>(FindObjectsSortMode.None))
        {
            kunci.Interact();
            yield return new WaitForSeconds(0.2f);
        }
        Assert.IsTrue(RunSession.Current.LiftOpen);
        Object.FindObjectsByType<LiftExit>(FindObjectsSortMode.None).Single().Interact();
        yield return Tunggu(() => SceneManager.GetActiveScene().name == "OutroCutscene", 15f, "outro tidak terbuka");
        Assert.AreEqual(11, RunSession.Seed);
    }

    [UnityTest]
    public IEnumerator MatiMengulangDenahYangSama()
    {
        RunSession.NewGame(12);
        yield return Muat();
        var lama = RunSession.Current;
        lama.TakeKey();
        for (int i = 0; i < 3; i++) lama.LoseLife(1000 + i * 10);
        Assert.IsTrue(lama.IsOver);
        yield return Tunggu(() => RunSession.Current != lama && FloorBuilder.Instance != null, 15f, "putaran tidak diulang");
        yield return null;
        Assert.AreEqual(12, RunSession.Seed);
        Assert.AreEqual(1, RunSession.Attempt);
        Assert.AreEqual(0, RunSession.Current.Keys);
        Assert.AreEqual(3, RunSession.Current.Lives);
        Assert.AreEqual(1f, Time.timeScale);
        Assert.IsFalse(AudioListener.pause);
    }

    [UnityTest]
    public IEnumerator UlangDariPauseMengacakKunciDanWaktuNormal()
    {
        RunSession.NewGame(13);
        yield return Muat();
        var lama = RunSession.Current;
        var menu = GameObject.Find("PauseManager");
        menu.SendMessage("PauseGame");
        Assert.AreEqual(0f, Time.timeScale);
        menu.SendMessage("RestartLevel");
        yield return Tunggu(() => RunSession.Current != lama, 15f, "tidak dimuat ulang");
        yield return null;
        Assert.AreEqual(13, RunSession.Seed);
        Assert.AreEqual(1, RunSession.Attempt);
        Assert.AreEqual(1f, Time.timeScale);
        Assert.IsFalse(AudioListener.pause);
    }

    [UnityTest]
    public IEnumerator PemainMulaiDiLobiDanAngelDiNavMesh()
    {
        RunSession.NewGame(14);
        yield return Muat();
        yield return new WaitForSeconds(0.5f);
        var lantai = FloorBuilder.Instance;
        var pemain = GameObject.FindGameObjectWithTag("Player").transform.position;
        var sel = new Vector2Int(
            Mathf.RoundToInt(pemain.x / FloorLayout.CellSize + (FloorLayout.Size - 1) * 0.5f),
            Mathf.RoundToInt(pemain.z / FloorLayout.CellSize + (FloorLayout.Size - 1) * 0.5f));
        Assert.AreEqual(RoomType.Lobi, lantai.Layout.RoomAt(sel)?.Type);
        Assert.Greater(pemain.y, 0.5f, "pemain jatuh menembus lantai");
        var angel = GameObject.Find("WeepingAngel").GetComponent<NavMeshAgent>();
        Assert.IsTrue(angel.isOnNavMesh);
        Assert.GreaterOrEqual(Vector3.Distance(angel.transform.position, pemain), 15f);
    }

    [UnityTest]
    public IEnumerator TujuanAwalDiberitahukan()
    {
        RunSession.NewGame(15);
        yield return Muat();
        StringAssert.Contains("Cari 3 kunci", NotificationUI.Instance.objectiveText.text);
        RunSession.Current.TakeKey();
        StringAssert.Contains("2 kunci", NotificationUI.Instance.objectiveText.text);
        RunSession.Current.TakeKey();
        RunSession.Current.TakeKey();
        StringAssert.Contains("lift", NotificationUI.Instance.objectiveText.text);
    }

    [UnityTest]
    public IEnumerator PesanKunciTidakTertahanPesanLama()
    {
        RunSession.NewGame(17);
        yield return Muat();
        NotificationUI.Instance.Show("Pesan lama", 30f);
        yield return null;
        RunSession.Current.TakeKey();
        yield return null;
        Assert.AreEqual("Kunci 1/3", NotificationUI.Instance.messageText.text);
    }

    [UnityTest]
    public IEnumerator AngelMuatDiPintu()
    {
        RunSession.NewGame(18);
        yield return Muat();
        var angel = GameObject.Find("WeepingAngel");
        var tinggi = angel.GetComponentsInChildren<Renderer>().Max(r => r.bounds.max.y) - angel.transform.position.y;
        Assert.LessOrEqual(tinggi, 2.15f);
        Assert.GreaterOrEqual(tinggi, 1.8f);
    }

    [UnityTest]
    public IEnumerator PetaTidakMenampilkanKunci()
    {
        RunSession.NewGame(16);
        yield return Muat();
        int peta = LayerMask.NameToLayer("Peta");
        Assert.GreaterOrEqual(peta, 0, "layer Peta belum ada");
        var kameraPeta = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Single(c => c.orthographic);
        Assert.AreEqual(1 << peta, kameraPeta.cullingMask);
        Assert.AreEqual(0, Camera.main.cullingMask & (1 << peta));
        Assert.IsTrue(FloorBuilder.Instance.GetComponentsInChildren<Renderer>().Any(r => r.gameObject.layer == peta));
        Assert.IsFalse(Object.FindObjectsByType<KeyItem>(FindObjectsSortMode.None)
            .SelectMany(k => k.GetComponentsInChildren<Renderer>()).Any(r => r.gameObject.layer == peta));
    }
}
