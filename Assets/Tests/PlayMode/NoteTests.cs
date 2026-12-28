using System.Collections;
using System.Linq;
using NUnit.Framework;
using SeventhFloor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class NoteTests
{
    [UnityTearDown]
    public IEnumerator Bersihkan()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        var kosong = SceneManager.CreateScene("Kosong " + System.Guid.NewGuid());
        var lama = SceneManager.GetActiveScene();
        SceneManager.SetActiveScene(kosong);
        yield return SceneManager.UnloadSceneAsync(lama);
    }

    [UnityTest]
    public IEnumerator MembacaMenghentikanWaktuDanBisaDibukaLagiDariJeda()
    {
        RunSession.NewGame(41);
        yield return SceneManager.LoadSceneAsync("MainScene");
        Time.timeScale = 10f;
        while (GameObject.Find("ControlHUD") == null) yield return null;
        Time.timeScale = 1f;
        AngelAI.Instance.StopHunt();
        var catatan = FloorBuilder.Instance.GetComponentsInChildren<NoteItem>(true);
        Assert.AreEqual(4, catatan.Length);
        Assert.IsTrue(catatan.All(c => c.GetComponentInParent<Searchable>().Room == c.Room), "catatan di ruangan yang salah");

        var ruang = catatan[0].Room;
        catatan[0].Interact();
        Assert.IsTrue(NoteReader.IsOpen);
        Assert.AreEqual(0f, Time.timeScale);
        Assert.AreEqual(NoteLibrary.TextFor(ruang), NoteReader.Instance.bodyText.text);
        StringAssert.Contains("1/7", NoteReader.Instance.countText.text);
        yield return null;
        Assert.IsTrue(NoteReader.IsOpen, "langsung tertutup oleh tombol yang membukanya");
        NoteReader.Instance.Close();
        Assert.AreEqual(1f, Time.timeScale);
        Assert.IsTrue(Object.FindFirstObjectByType<PlayerMovement>().enabled);
        CollectionAssert.AreEqual(new[] { ruang }, RunSession.NotesFound);

        var jeda = GameObject.Find("PauseManager");
        jeda.SendMessage("PauseGame");
        jeda.SendMessage("OpenNotes");
        yield return null;
        var daftar = Object.FindFirstObjectByType<NoteList>();
        Assert.AreEqual(1, daftar.rows.Count(r => r.interactable));
        daftar.rows.Single(r => r.interactable).onClick.Invoke();
        Assert.IsTrue(NoteReader.IsOpen);
        NoteReader.Instance.Close();
        Assert.AreEqual(0f, Time.timeScale, "menutup catatan tidak boleh melanjutkan permainan yang dijeda");
        jeda.SendMessage("ResumeGame");
        Assert.AreEqual(1f, Time.timeScale);
    }
}
