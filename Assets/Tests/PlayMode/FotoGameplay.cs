using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SeventhFloor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Bukan tes: memotret MainScene saat berjalan, termasuk HUD. Jalankan manual lewat filter.</summary>
[Explicit]
public class FotoGameplay
{
    const string Dir = "Library/Floor7Preview";

    static void Foto(string nama)
    {
        var cam = Camera.main;
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (!c.isRootCanvas) continue;
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = cam;
            c.planeDistance = 0.1f;
        }
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt;
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        Directory.CreateDirectory(Dir);
        File.WriteAllBytes($"{Dir}/{nama}.png", tex.EncodeToPNG());
        RenderTexture.active = null;
    }

    static void Lihat(Transform pemain, Vector3 dari, Vector3 ke)
    {
        pemain.GetComponent<CharacterController>().enabled = false;
        pemain.position = new Vector3(dari.x, 0.98f, dari.z);
        var datar = ke - dari; datar.y = 0;
        pemain.rotation = Quaternion.LookRotation(datar);
        Camera.main.transform.LookAt(ke);
    }

    [UnityTest]
    public IEnumerator Ambil()
    {
        RunSession.NewGame(3);
        yield return SceneManager.LoadSceneAsync("MainScene");
        yield return null;
        yield return new WaitForSeconds(9f);
        Foto("game-1-mulai");
        var pemain = GameObject.FindGameObjectWithTag("Player").transform;
        foreach (var s in pemain.GetComponents<MonoBehaviour>()) if (s.GetType().Name == "PlayerMovement") s.enabled = false;
        var angel = GameObject.Find("WeepingAngel");
        foreach (var s in angel.GetComponents<MonoBehaviour>()) s.enabled = false;

        var kunci = Object.FindObjectsByType<KeyItem>(FindObjectsSortMode.None).First();
        var k = kunci.transform.position;
        Lihat(pemain, k + new Vector3(k.x > 0 ? -0.9f : 0.9f, 0, 1.2f), k);
        yield return new WaitForSeconds(0.5f);
        Foto("game-2-kunci");
        kunci.Interact();
        yield return new WaitForSeconds(0.3f);
        Foto("game-3-kunci-diambil");

        var p = FloorBuilder.Instance.PlayerSpawn;
        var agen = angel.GetComponent<UnityEngine.AI.NavMeshAgent>();
        agen.enabled = false;
        var depan = FloorBuilder.Instance.PlayerSpawnRotation * Vector3.forward;
        angel.transform.SetPositionAndRotation(p + depan * 3f, Quaternion.LookRotation(-depan));
        Lihat(pemain, p, p + depan * 3f + Vector3.up * 1.3f);
        yield return new WaitForSeconds(2f);
        Foto("game-4-angel");
        foreach (var s in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            if (s.GetType().Name == "PhoneController") s.SendMessage("TogglePhone");
        yield return new WaitForSeconds(0.3f);
        Foto("game-5-hp");
        RunSession.Current.TakeKey();
        RunSession.Current.TakeKey();
        var lift = Object.FindFirstObjectByType<LiftExit>().transform;
        Lihat(pemain, lift.position - lift.forward * 3f, lift.position + Vector3.up * 1.4f);
        yield return new WaitForSeconds(2.5f);
        Foto("game-6-lift");
        agen.enabled = true;
        RunSession.Current.LoseLife(Time.time);
        yield return null;
        Foto("game-7-terluka");
        Assert.Pass();
    }
}
