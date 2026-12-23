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
            if (!c.isRootCanvas || c.gameObject.layer == LayerMask.NameToLayer("Peta")) continue;
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = cam;
            c.planeDistance = cam.nearClipPlane + 0.05f;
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
    public IEnumerator Menu()
    {
        yield return SceneManager.LoadSceneAsync("MainMenuScene");
        yield return null;
        yield return null;
        Foto("menu-1-utama");
        var menu = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(m => m.GetType().Name == "MainMenuManager");
        menu.SendMessage("BukaSettings");
        yield return null;
        Foto("menu-2-pengaturan");
        yield return SceneManager.LoadSceneAsync("IntroCutscene");
        // Di game UI selalu di atas video; di foto ini UI ikut kamera, jadi videonya dipindah ke belakang.
        Object.FindFirstObjectByType<UnityEngine.Video.VideoPlayer>().renderMode = UnityEngine.Video.VideoRenderMode.CameraFarPlane;
        yield return new WaitForSeconds(4f);
        Foto("menu-6-intro");
        RunSession.NewGame(3);
        yield return SceneManager.LoadSceneAsync("MainScene");
        yield return new WaitForSeconds(9f);
        GameObject.Find("PauseManager").SendMessage("PauseGame");
        yield return null;
        Foto("menu-3-jeda");
        GameObject.Find("PauseManager").SendMessage("OpenOptions");
        yield return null;
        Foto("menu-4-jeda-pengaturan");
        GameObject.Find("PauseManager").SendMessage("ResumeGame");
        yield return SceneManager.LoadSceneAsync("OutroCutscene");
        yield return new WaitForSeconds(6f);
        Foto("menu-5-outro");
    }

    [UnityTest]
    public IEnumerator Bahaya()
    {
        RunSession.NewGame(3);
        yield return SceneManager.LoadSceneAsync("MainScene");
        yield return new WaitForSeconds(9f);
        AngelAI.Instance.StopHunt();
        yield return new WaitForSeconds(12f);
        Foto("game-18-tombol-kecil");
        var pemain = GameObject.FindGameObjectWithTag("Player").transform;
        var lantai = FloorBuilder.Instance;
        // Menghadap dinding, Angel datang dari samping kiri belakang.
        AngelAI.Instance.Relocate(lantai.NearestWalkable(pemain.position + pemain.forward * 5f));
        pemain.Rotate(0, 125f, 0);
        AngelAI.Instance.BeginHunt();
        yield return new WaitForSeconds(0.5f);
        Foto("game-19-bahaya");
        for (float t = 0; t < 8f && RunSession.Current.Lives == 3; t += Time.deltaTime) yield return null;
        yield return new WaitForSeconds(0.6f);
        Foto("game-20-tertangkap");
    }

    [UnityTest]
    public IEnumerator Tablet()
    {
        RunSession.NewGame(3);
        yield return SceneManager.LoadSceneAsync("MainScene");
        yield return new WaitForSeconds(9f);
        var angel = AngelAI.Instance;
        angel.StopHunt();
        var tablet = Object.FindFirstObjectByType<PhoneController>();
        var pemain = GameObject.FindGameObjectWithTag("Player").transform;
        var lantai = FloorBuilder.Instance;
        var kunci = lantai.KeysLeft.First();
        var kosong = lantai.Layout.Rooms.First(r => r.Type != RoomType.Lobi && !lantai.KeyRooms.Contains(r.Type));
        void Pergi(Vector3 ke) => pemain.GetComponent<PlayerMovement>().Teleport(lantai.NearestWalkable(ke), pemain.rotation);
        Pergi(lantai.Layout.AreaCenter(kosong.Area));
        yield return new WaitForSeconds(1f);
        Foto("game-21-ruangan-kosong");
        tablet.SendMessage("TogglePhone");
        yield return new WaitForSeconds(0.13f);
        Foto("game-22-tablet-naik");
        yield return new WaitForSeconds(1f);
        Foto("game-23-tablet-kosong");
        Pergi(lantai.Layout.AreaCenter(lantai.Layout.Room(kunci.Room).Area));
        yield return new WaitForSeconds(0.6f);
        Foto("game-24-tablet-kunci");
        var ruang = lantai.Layout.Room(kunci.Room).Area;
        Pergi(lantai.Layout.CellCenter(ruang.min) + new Vector3(0, 0, -4f));
        pemain.GetComponent<Flashlight>().Toggle();
        yield return new WaitForSeconds(0.6f);
        Foto("game-25-tablet-senter");
        Pergi(lantai.PlayerSpawn);
        angel.Relocate(lantai.NearestWalkable(pemain.position + pemain.forward * 5f));
        yield return new WaitForSeconds(0.6f);
        Foto("game-26-tablet-gangguan");
        tablet.SendMessage("TogglePhone");
        yield return new WaitForSeconds(0.6f);
        RunSession.Current.TakeCoin();
        var pelempar = pemain.GetComponent<CoinThrower>();
        pelempar.key = KeyCode.None;
        angel.transform.rotation = Quaternion.LookRotation(-pemain.forward);
        Camera.main.transform.localRotation = Quaternion.identity;
        pelempar.enabled = false; pelempar.enabled = true;
        pelempar.BeginAim();
        Debug.Log("Floor7 tepat sasaran: " + pelempar.OnTarget);
        Foto("game-27-bidik-angel");
        pelempar.Cancel();
        pelempar.Throw();
        yield return new WaitForSeconds(0.75f);
        Foto("game-28-melambat");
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
        foreach (var h in Object.FindObjectsByType<PhoneController>(FindObjectsSortMode.None)) h.SendMessage("TogglePhone");

        // Loker: dari luar, dari dalam, dan setelah tergores.
        agen.enabled = true;
        var hp = pemain.GetComponent<PlayerHiding>();
        var senter = pemain.GetComponent<Flashlight>();
        var loker = Locker.All.OrderBy(l => Vector3.Distance(l.transform.position, p)).First();
        var muka = loker.transform.forward;
        senter.Toggle();
        Lihat(pemain, loker.transform.position + muka * 2.2f + loker.transform.right * 0.8f, loker.transform.position + Vector3.up * 1.1f);
        yield return new WaitForSeconds(0.4f);
        Foto("game-8-loker");
        agen.Warp(loker.transform.position + muka * 3f);
        angel.transform.rotation = Quaternion.LookRotation(-muka);
        senter.Toggle();
        hp.Enter(loker);
        yield return new WaitForSeconds(1f);
        Foto("game-9-dalam-loker");
        hp.Leave(); hp.Enter(loker); hp.Leave();
        yield return null;
        senter.Toggle();
        agen.Warp(FloorBuilder.Instance.AngelSpawn);
        Lihat(pemain, loker.transform.position + muka * 1.8f, loker.transform.position + Vector3.up * 1.1f);
        yield return new WaitForSeconds(0.3f);
        Foto("game-10-loker-tergores");
        FloorBuilder.Instance.GetComponent<LampEffects>().Dark = true;
        yield return null; yield return null;
        Foto("game-11-gelap-dengan-senter");
        FloorBuilder.Instance.GetComponent<LampEffects>().Dark = false;
        var baterai = Object.FindFirstObjectByType<BatteryItem>().transform.position;
        Lihat(pemain, baterai + new Vector3(baterai.x > 0 ? -0.9f : 0.9f, 0, 1f), baterai);
        yield return new WaitForSeconds(0.3f);
        Foto("game-12-baterai");
        // Bidikan koin, koin melayang, dan riak bunyinya.
        for (int i = 0; i < 4; i++) RunSession.Current.TakeCoin();
        Lihat(pemain, p, p + depan * 5f + Vector3.up * 0.6f);
        var pelempar = pemain.GetComponent<CoinThrower>();
        pelempar.key = KeyCode.None;
        senter.Toggle();
        yield return new WaitForSeconds(0.3f);
        var tangan = pelempar.held.localPosition;
        pelempar.held.localPosition = tangan + Vector3.up * 0.22f;
        pelempar.held.gameObject.SetActive(true);
        Assert.IsTrue(pelempar.BeginAim());
        Foto("game-15-bidik");
        pelempar.Cancel();
        senter.Toggle();
        yield return new WaitForSeconds(0.3f);
        pelempar.Throw();
        yield return new WaitForSeconds(0.14f);
        Foto("game-16-lempar");
        yield return new WaitForSeconds(0.65f);
        Foto("game-17-riak");
        agen.enabled = false;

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

        Lihat(pemain, p, p + depan * 3f + Vector3.up * 1.3f);
        RunSession.Current.LoseLife(Time.time + 100);
        RunSession.Current.LoseLife(Time.time + 200);
        var adegan = Camera.main.GetComponent<Jumpscare>();
        yield return new WaitForSecondsRealtime(1.1f);
        Foto("game-13-menangis");
        while (!adegan.Attacking) yield return null;
        yield return new WaitForSecondsRealtime(0.5f);
        Foto("game-14-menerkam");
        Assert.Pass();
    }
}
