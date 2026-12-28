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
            // Lebih jauh di cutscene: pada lensa sempit, tulisan yang terlalu dekat tidak ikut tergambar.
            c.planeDistance = cam.nearClipPlane + (CutsceneDirector.Current != null ? 0.22f : 0.05f);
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
        RunSession.NewGame(3);
        SaveGame.Write();
        yield return SceneManager.LoadSceneAsync("MainMenuScene");
        yield return null;
        yield return null;
        Foto("menu-1-utama");
        var menu = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(m => m.GetType().Name == "MainMenuManager");
        menu.SendMessage("ModeDeveloper");
        yield return null;
        Foto("menu-7-kesulitan");
        menu.SendMessage("BukaSettings");
        yield return null;
        Foto("menu-2-pengaturan");
        RunSession.NewGame(3);
        yield return SceneManager.LoadSceneAsync("MainScene");
        yield return new WaitForSeconds(9f);
        GameObject.Find("PauseManager").SendMessage("PauseGame");
        yield return null;
        Foto("menu-3-jeda");
        GameObject.Find("PauseManager").SendMessage("OpenOptions");
        yield return null;
        Foto("menu-4-jeda-pengaturan");
        GameObject.Find("PauseManager").SendMessage("CloseOptions");
        RunSession.NotesFound.Add(RoomType.Dapur);
        RunSession.NotesFound.Add(RoomType.KamarMandi);
        GameObject.Find("PauseManager").SendMessage("OpenNotes");
        yield return null;
        Foto("menu-8-daftar-catatan");
        NoteReader.Instance.Show(RoomType.KamarOrangTua);
        yield return new WaitForSecondsRealtime(0.4f);
        Foto("menu-9-catatan");
        NoteReader.Instance.Close();
        GameObject.Find("PauseManager").SendMessage("ResumeGame");
    }

    /// <summary>Memotret satu cutscene dari awal sampai pindah scene.</summary>
    static IEnumerator Rekam(string scene, string nama, float jarak)
    {
        AudioListener.volume = 0f;
        yield return SceneManager.LoadSceneAsync(scene);
        Time.timeScale = 3f;
        float berikut = Time.time + 0.6f;
        for (int i = 0; CutsceneDirector.Current != null && !CutsceneDirector.Current.Leaving; )
        {
            if (Time.time >= berikut && CutsceneDirector.Current.screen.Black < 0.98f)
            {
                berikut = Time.time + jarak;
                Foto($"adegan-{nama}-{i++:00}-{CutsceneDirector.Current.Moment}");
            }
            yield return null;
        }
        Time.timeScale = 1f;
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator Adegan()
    {
        foreach (var lama in Directory.Exists(Dir) ? Directory.GetFiles(Dir, "adegan-*.png") : new string[0]) File.Delete(lama);
        RunSession.NewGame(3);
        yield return Rekam("IntroCutscene", "a", 1.5f);
        RunSession.Retry(escaped: true);
        yield return Rekam("OutroCutscene", "b", 1.8f);
        RunSession.Retry(escaped: true);
        yield return Rekam("OutroCutscene", "c", 1.2f);
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator Akhir()
    {
        foreach (var lama in Directory.Exists(Dir) ? Directory.GetFiles(Dir, "akhir-*.png") : new string[0]) File.Delete(lama);
        RunSession.NewGame(3);
        for (int i = 0; i < 3; i++) RunSession.Retry(escaped: true);
        RunSession.Elapsed = 1534f;
        AudioListener.volume = 0f;
        yield return SceneManager.LoadSceneAsync("EndingScene");
        var akhir = (EndingDirector)CutsceneDirector.Current;
        var jalan = akhir.walker;
        float berikut = Time.time + 1.2f;
        int n = 0;
        while (!akhir.Leaving)
        {
            if (akhir.Playable)
            {
                var ke = akhir.mother.transform.position - jalan.transform.position;
                ke.y = 0f;
                // Keluar dari lift dulu, baru berbelok ke arah Ibu.
                if (jalan.transform.position.z > -1.9f) jalan.transform.rotation = Quaternion.RotateTowards(jalan.transform.rotation, Quaternion.LookRotation(ke), 40f * Time.deltaTime);
                jalan.Walk(Vector2.up, Time.deltaTime);
            }
            if (Time.time >= berikut && akhir.screen.Black < 0.98f)
            {
                berikut = Time.time + (akhir.mother.turn > 0f ? 0.4f : 1.1f);
                Foto($"akhir-{n++:00}");
            }
            yield return null;
        }
        yield return new WaitForSeconds(2f);
        Foto("akhir-50-angka");
        while (!akhir.result.Shown) yield return null;
        yield return new WaitForSeconds(5f);
        Foto("akhir-51-hasil");
        akhir.result.OpenCredits();
        yield return new WaitForSeconds(9f);
        Foto("akhir-52-kredit");
        yield return new WaitForSeconds(9f);
        Foto("akhir-53-kredit");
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

    /// <summary>Berdiri di depan perabot dan menatap isinya.</summary>
    static void Hadapi(Transform pemain, Searchable perabot)
    {
        var tengah = perabot.Aim;
        var depan = perabot.front.forward;
        var pilihan = Enumerable.Range(0, 24).SelectMany(i => new[] { 1.1f, 1.4f, 1.7f }.Select(r => Quaternion.Euler(0, i * 15f, 0) * depan * r))
            .Where(d => UnityEngine.AI.NavMesh.SamplePosition(new Vector3(tengah.x, 0, tengah.z) + d, out _, 0.12f, UnityEngine.AI.NavMesh.AllAreas))
            .Select(d => new Vector3(tengah.x, 1.58f, tengah.z) + d)
            .Where(m => !Physics.Linecast(m, Vector3.MoveTowards(tengah, m, 0.5f), ~0, QueryTriggerInteraction.Ignore));
        var mata = pilihan.OrderByDescending(m => Vector3.Dot((m - tengah).normalized, depan)).DefaultIfEmpty(tengah + depan * 1.3f).First();
        Lihat(pemain, mata, tengah);
    }

    [UnityTest]
    public IEnumerator Hp()
    {
        RunSession.NewGame(3);
        Time.timeScale = 6f;
        yield return SceneManager.LoadSceneAsync("MainScene");
        yield return new WaitForSeconds(9f);
        Time.timeScale = 1f;
        var angel = AngelAI.Instance;
        angel.StopHunt();
        var hp = Object.FindFirstObjectByType<PhoneController>();
        var pemain = GameObject.FindGameObjectWithTag("Player").transform;
        var lantai = FloorBuilder.Instance;
        var kosong = lantai.Layout.Rooms.First(r => r.Type != RoomType.Lobi && !lantai.KeyRooms.Contains(r.Type));
        void Pergi(Vector3 ke) => pemain.GetComponent<PlayerMovement>().Teleport(lantai.NearestWalkable(ke), pemain.rotation);
        hp.SendMessage("TogglePhone");
        yield return new WaitForSeconds(1f);
        Foto("game-22-hp-awal");
        Pergi(lantai.Layout.AreaCenter(kosong.Area));
        yield return new WaitForSeconds(1f);
        Foto("game-23-hp-ruangan");
        Object.FindFirstObjectByType<PhoneInbox>().Receive("Ibu", "Sudah makan, Nak?", "00.07");
        Pergi(lantai.PlayerSpawn);
        yield return new WaitForSeconds(1f);
        Foto("game-24-hp-pesan");
        pemain.GetComponent<Flashlight>().Toggle();
        MapFog.RevealAll = true;
        yield return new WaitForSeconds(1f);
        Foto("game-25-hp-semua-peta");
        MapFog.RevealAll = false;
        pemain.GetComponent<Flashlight>().Toggle();
        angel.Relocate(lantai.NearestWalkable(pemain.position + pemain.forward * 5f));
        yield return new WaitForSeconds(0.6f);
        Foto("game-26-hp-gangguan");
        hp.SendMessage("TogglePhone");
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

    /// <summary>Tiap jenis perabot saat tertutup dan terbuka di ruangannya, dari mata pemain.</summary>
    [UnityTest]
    public IEnumerator Perabot()
    {
        RunSession.NewGame(3);
        Time.timeScale = 6f;
        yield return SceneManager.LoadSceneAsync("MainScene");
        yield return new WaitForSeconds(9f);
        Time.timeScale = 1f;
        AngelAI.Instance.StopHunt();
        var lantai = FloorBuilder.Instance;
        var pemain = GameObject.FindGameObjectWithTag("Player").transform;
        pemain.GetComponent<PlayerMovement>().enabled = false;
        pemain.GetComponent<Flashlight>().Toggle();
        // Dari dekat, menunduk ke isinya seperti orang yang sedang menggeledah.
        IEnumerator Geledah(Searchable tempat, string nama)
        {
            Hadapi(pemain, tempat);
            yield return new WaitForSeconds(0.2f);
            if (!tempat.IsOpen) tempat.Interact();
            yield return new WaitForSeconds(tempat.seconds + 0.2f);
            var isi = tempat.slots.OrderByDescending(s => s.point.childCount).First().point.position;
            Lihat(pemain, Camera.main.transform.position, isi);
            yield return null;
            Foto(nama);
        }
        foreach (var kunci in lantai.KeysLeft.ToArray())
        {
            var tempat = kunci.GetComponentInParent<Searchable>();
            yield return Geledah(tempat, $"cari-kunci-{tempat.body.name}");
        }
        yield return Geledah(lantai.GetComponentInChildren<NoteItem>(true).GetComponentInParent<Searchable>(), "cari-catatan");
        foreach (var koin in lantai.GetComponentsInChildren<CoinItem>(true).Where(k => k.Stored).Take(3))
        {
            var tempat = koin.GetComponentInParent<Searchable>();
            yield return Geledah(tempat, $"cari-koin-{tempat.body.name}-{tempat.name}");
        }
        foreach (var baterai in lantai.GetComponentsInChildren<BatteryItem>(true).Take(2))
        {
            var tempat = baterai.GetComponentInParent<Searchable>();
            yield return Geledah(tempat, $"cari-baterai-{tempat.body.name}-{tempat.name}");
        }
        foreach (var jenis in lantai.Furniture.Where(f => !f.IsOpen).GroupBy(f => f.body.name + f.label).Select(g => g.First()).ToArray())
            yield return Geledah(jenis, $"cari-{jenis.body.name}-{jenis.label}");
    }

    /// <summary>Berdiri dan jongkok di depan peti, meja, dan saat Angel mencari di seberang meja.</summary>
    [UnityTest]
    public IEnumerator Jongkok()
    {
        RunSession.NewGame(3);
        Time.timeScale = 6f;
        yield return SceneManager.LoadSceneAsync("MainScene");
        yield return new WaitForSeconds(9f);
        Time.timeScale = 1f;
        var angel = AngelAI.Instance;
        angel.StopHunt();
        var lantai = FloorBuilder.Instance;
        var pemain = GameObject.FindGameObjectWithTag("Player").transform;
        var gerak = pemain.GetComponent<PlayerMovement>();
        gerak.enabled = false;
        Foto("jongkok-0-tombol");
        pemain.GetComponent<Flashlight>().Toggle();
        IEnumerator Badan(bool jongkok)
        {
            pemain.GetComponent<CharacterController>().enabled = true;
            for (float t = 0; t < 0.4f; t += Time.deltaTime) { gerak.Walk(Vector2.zero, false, jongkok, Time.deltaTime); yield return null; }
        }
        foreach (var peti in lantai.Furniture.Where(f => f.slots.Min(t => t.point.position.y) < 0.4f).OrderBy(f => f.label.Contains("laci")).GroupBy(f => f.body.name).Select(g => g.First()).Take(6).ToArray())
        {
            Hadapi(pemain, peti);
            peti.Interact();
            yield return new WaitForSeconds(peti.seconds + 0.2f);
            var isi = peti.slots.OrderBy(t => t.point.position.y).First().point.position;
            foreach (bool jongkok in new[] { false, true })
            {
                yield return Badan(jongkok);
                Camera.main.transform.LookAt(isi);
                Foto($"jongkok-1-{peti.body.name}-{(jongkok ? "jongkok" : "berdiri")}");
            }
            yield return Badan(false);
        }
        // Meja kerja di Lobi: Angel di satu sisi, pemain di sisi lainnya.
        var meja = lantai.Layout.AreaCenter(lantai.Layout.Room(RoomType.Lobi).Area);
        var sini = lantai.NearestWalkable(meja + Vector3.back * 0.95f);
        gerak.Teleport(sini, Quaternion.identity);
        angel.Relocate(lantai.NearestWalkable(meja + Vector3.forward * 1.9f));
        angel.transform.rotation = Quaternion.LookRotation(Vector3.back);
        foreach (bool jongkok in new[] { false, true })
        {
            yield return Badan(jongkok);
            Camera.main.transform.LookAt(angel.transform.position + Vector3.up * (jongkok ? 1.2f : 1.5f));
            yield return null;
            Foto($"jongkok-2-meja-{(jongkok ? "jongkok" : "berdiri")}");
        }
        // Tertangkap selagi jongkok.
        angel.Relocate(lantai.NearestWalkable(sini + Vector3.back * 1.3f));
        gerak.enabled = true;
        RunSession.Current.LoseLife(Time.time);
        yield return new WaitForSeconds(0.7f);
        Foto("jongkok-3-tertangkap");
    }

    /// <summary>Koin di lantai, dari ketinggian mata, dengan dan tanpa senter.</summary>
    [UnityTest]
    public IEnumerator Koin()
    {
        RunSession.NewGame(3);
        Time.timeScale = 6f;
        yield return SceneManager.LoadSceneAsync("MainScene");
        yield return new WaitForSeconds(9f);
        Time.timeScale = 1f;
        AngelAI.Instance.StopHunt();
        var lantai = FloorBuilder.Instance;
        var pemain = GameObject.FindGameObjectWithTag("Player").transform;
        pemain.GetComponent<PlayerMovement>().enabled = false;
        Debug.Log("Floor7 isi: " + string.Join(", ", lantai.Furniture.GroupBy(f => f.Room).Select(g => $"{g.Key} {g.Select(f => f.body).Distinct().Count()} perabot/{g.Count()} bagian")));
        var koin = lantai.GetComponentsInChildren<CoinItem>().Where(k => !k.Stored).ToArray();
        for (int i = 0; i < 2; i++)
        {
            var p = koin[i * 9].transform.position;
            var mata = new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left }.Select(d => lantai.NearestWalkable(p + d * 3.2f) + Vector3.up * 1.58f)
                .OrderBy(m => Physics.Linecast(m, p + Vector3.up * 0.1f, ~0, QueryTriggerInteraction.Ignore) ? 1 : 0).First();
            Lihat(pemain, mata, p + Vector3.up * 0.5f);
            for (int k = 0; k < 3; k++)
            {
                if (k == 2) pemain.GetComponent<Flashlight>().Toggle();
                yield return new WaitForSeconds(0.45f);
                Foto($"koin-{i}-{k}");
            }
            pemain.GetComponent<Flashlight>().Toggle();
        }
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

        var kunci = FloorBuilder.Instance.KeysLeft.First();
        var tempat = kunci.GetComponentInParent<Searchable>();
        Hadapi(pemain, tempat);
        tempat.Interact();
        yield return new WaitForSeconds(tempat.seconds + 0.2f);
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
        var simpanan = FloorBuilder.Instance.Furniture.First(f => f.GetComponentInChildren<BatteryItem>(true) != null && !f.IsOpen);
        Hadapi(pemain, simpanan);
        simpanan.Interact();
        yield return new WaitForSeconds(simpanan.seconds + 0.2f);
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
