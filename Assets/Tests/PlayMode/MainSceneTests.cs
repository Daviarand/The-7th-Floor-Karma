using System.Collections;
using System.Linq;
using NUnit.Framework;
using SeventhFloor;
using TMPro;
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
        var ruangan = FloorBuilder.Instance.Layout.Rooms.Select(r => (r.Type, r.Area)).ToArray();
        lama.TakeKey();
        for (int i = 0; i < 3; i++) lama.LoseLife(1000 + i * 10);
        Assert.IsTrue(lama.IsOver);
        yield return Tunggu(() => RunSession.Current != lama && FloorBuilder.Instance != null, 15f, "putaran tidak diulang");
        yield return null;
        Assert.AreEqual(12, RunSession.Seed);
        CollectionAssert.AreEqual(ruangan, FloorBuilder.Instance.Layout.Rooms.Select(r => (r.Type, r.Area)));
        Assert.AreEqual(1, RunSession.Attempt);
        Assert.AreEqual(0, RunSession.Current.Keys);
        Assert.AreEqual(3, RunSession.Current.Lives);
        Assert.AreEqual(1f, Time.timeScale);
        Assert.IsFalse(AudioListener.pause);
    }

    [UnityTest]
    public IEnumerator JumpscareTerlihatDariDalamLokerSaatGelap()
    {
        RunSession.NewGame(22);
        yield return Muat();
        yield return TungguTiba();
        var lama = RunSession.Current;
        PlayerHiding.Instance.Enter(Locker.All.First());
        yield return new WaitForSeconds(1f);
        FloorBuilder.Instance.GetComponent<LampEffects>().Dark = true;
        for (int i = 0; i < 3; i++) lama.LoseLife(1000 + i * 10);
        var adegan = Camera.main.GetComponent<Jumpscare>();
        Assert.IsTrue(adegan.Playing);
        yield return Tunggu(() => adegan.Attacking, 6f, "Angel tidak menerkam");
        yield return new WaitForSecondsRealtime(0.4f);
        Assert.IsTrue(adegan.GetComponentInChildren<DoctorVisual>().visualAttack.activeInHierarchy);
        Assert.AreEqual(0f, GameObject.Find("Canvas").GetComponent<CanvasGroup>().alpha, "HUD menutupi wajahnya");

        var kamera = Camera.main;
        var rt = new RenderTexture(160, 90, 24);
        kamera.targetTexture = rt;
        kamera.Render();
        RenderTexture.active = rt;
        var foto = new Texture2D(160, 90, TextureFormat.RGB24, false);
        foto.ReadPixels(new Rect(0, 0, 160, 90), 0, 0);
        RenderTexture.active = null;
        kamera.targetTexture = null;
        float terang = foto.GetPixels(50, 15, 60, 60).Average(c => c.grayscale);
        Assert.Greater(terang, 0.08f, "wajah Angel tidak terlihat");
        Assert.Less(terang, 0.75f, "wajah Angel terlalu putih");
        yield return Tunggu(() => RunSession.Current != lama, 8f, "putaran tidak diulang");
    }

    [UnityTest]
    public IEnumerator UlangDariPauseMengacakKunciDanWaktuNormal()
    {
        RunSession.NewGame(13);
        yield return Muat();
        var lama = RunSession.Current;
        lama.TakeKey();
        var letakLama = LetakKunci();
        var menu = GameObject.Find("PauseManager");
        menu.SendMessage("PauseGame");
        Assert.AreEqual(1f, Time.timeScale, "pause saat layar masih gelap membuat game tampak macet");
        yield return TungguTiba();
        menu.SendMessage("PauseGame");
        Assert.AreEqual(0f, Time.timeScale);
        menu.SendMessage("RestartLevel");
        yield return Tunggu(() => RunSession.Current != lama, 15f, "tidak dimuat ulang");
        yield return null;
        Assert.AreEqual(13, RunSession.Seed);
        Assert.AreEqual(1, RunSession.Attempt);
        Assert.AreEqual(1f, Time.timeScale);
        Assert.IsFalse(AudioListener.pause);
        Assert.AreEqual(0, RunSession.Current.Keys);
        CollectionAssert.IsEmpty(LetakKunci().Intersect(letakLama), "kunci muncul lagi di tempat lama");
        yield return TungguTiba();
        yield return Tunggu(() => Teks("Letak kunci berubah"), 5f, "pemain tidak diberi tahu");
    }

    static Vector3[] LetakKunci() => Object.FindObjectsByType<KeyItem>(FindObjectsSortMode.None)
        .Select(k => FloorBuilder.Instance.transform.InverseTransformPoint(k.transform.position)).ToArray();

    static bool Teks(string isi) => Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Any(t => t.text.Contains(isi));

    /// <summary>Menunggu lift tiba dan layar terang, dipercepat.</summary>
    static IEnumerator TungguTiba()
    {
        Time.timeScale = 10f;
        yield return Tunggu(() => GameObject.Find("ControlHUD") != null, 10f, "layar tidak pernah terang");
        Time.timeScale = 1f;
    }

    [UnityTest]
    public IEnumerator TertangkapMemperlihatkanAngelLaluIaMenjauh()
    {
        RunSession.NewGame(24);
        yield return Muat();
        yield return TungguTiba();
        var pemain = Object.FindFirstObjectByType<PlayerMovement>();
        var kamera = Camera.main;
        AngelAI.Instance.Relocate(FloorBuilder.Instance.NearestWalkable(pemain.transform.position - pemain.transform.forward * 1.2f));
        yield return Tunggu(() => RunSession.Current.Lives == 2, 5f, "tidak tertangkap");
        StringAssert.Contains("menangkapmu", NotificationUI.Instance.messageText.text);
        var adegan = kamera.GetComponent<AngelGrab>();
        Assert.IsTrue(adegan.Playing);
        Assert.IsTrue(pemain.Frozen);
        yield return new WaitForSeconds(0.5f);
        var angel = AngelAI.Instance.transform;
        var wajah = kamera.WorldToViewportPoint(angel.position + angel.rotation * kamera.GetComponent<Jumpscare>().attackHead);
        Assert.That(wajah.z, Is.InRange(0.7f, 2f), "Angel tidak di depan mata");
        Assert.That(wajah.x, Is.InRange(0.4f, 0.6f));
        Assert.That(wajah.y, Is.InRange(0.4f, 0.6f));
        yield return Tunggu(() => !adegan.Playing, 5f, "adegan tidak selesai");
        yield return new WaitForSeconds(0.7f);
        Assert.IsFalse(pemain.Frozen);
        Assert.IsTrue(pemain.GetComponent<PlayerInteractor>().enabled);
        Assert.Greater(AngelAI.Instance.DistanceToPlayer, 9f);
        Assert.AreEqual(0f, GameObject.Find("CanvasTransition").GetComponentInChildren<CanvasGroup>().alpha, "layar tetap gelap");
        Assert.AreEqual(2, RunSession.Current.Lives);
    }

    [UnityTest]
    public IEnumerator PetunjukTombolMengecilTetapiTidakHilang()
    {
        RunSession.NewGame(25);
        yield return Muat();
        yield return TungguTiba();
        var daftar = Object.FindFirstObjectByType<ControlsHint>();
        Assert.Greater(daftar.transform.localScale.x, 0.95f);
        AngelAI.Instance.StopHunt();
        Time.timeScale = 10f;
        yield return new WaitForSeconds(13f);
        Assert.IsTrue(daftar.gameObject.activeInHierarchy);
        Assert.AreEqual(daftar.smallScale, daftar.transform.localScale.x, 0.01f);
        Assert.Greater(daftar.GetComponent<CanvasGroup>().alpha, 0.4f);
    }

    [UnityTest]
    public IEnumerator CeritaAwalMenyebutTigaLubangKunci()
    {
        RunSession.NewGame(19);
        yield return Muat();
        yield return TungguTiba();
        Time.timeScale = 5f;
        yield return Tunggu(() => Teks("tiga lubang kunci"), 10f, "cerita baru tidak tampil");
    }

    [UnityTest]
    public IEnumerator KunciKetigaLangsungMenyuruhLari()
    {
        RunSession.NewGame(20);
        yield return Muat();
        for (int i = 0; i < 3; i++) RunSession.Current.TakeKey();
        yield return null;
        StringAssert.Contains("LARI", NotificationUI.Instance.messageText.text);
        Assert.AreEqual(AngelState.Rage, AngelAI.Instance.State);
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
    public IEnumerator HudKoinSenterDanGangguanHp()
    {
        RunSession.NewGame(21);
        yield return Muat();
        RunSession.Current.TakeCoin();
        var hud = Object.FindFirstObjectByType<HudView>();
        Assert.AreEqual("1", hud.coinText.text);
        RunSession.Current.UseCoin();
        Assert.AreEqual("0", hud.coinText.text);
        yield return null;
        Assert.AreEqual("100%", hud.torchText.text);
        Assert.AreEqual(1f, hud.torchFill.fillAmount, 0.01f);
        var peta = Object.FindFirstObjectByType<MinimapCamera>();
        Assert.AreEqual(0f, peta.Interference, "Angel mulai jauh, peta harus bersih");
        var pemain = GameObject.FindGameObjectWithTag("Player").transform;
        AngelAI.Instance.Relocate(FloorBuilder.Instance.RandomPointNear(pemain.position, 6f));
        Object.FindFirstObjectByType<PhoneController>().SendMessage("TogglePhone");
        yield return null;
        yield return null;
        Assert.Greater(peta.Interference, 0f);
        yield return Tunggu(() => Teks("Sinyal terganggu"), 15f, "gangguan tidak dijelaskan");
    }

    static void Masuk(RoomType ruangan)
    {
        var lantai = FloorBuilder.Instance;
        var tujuan = lantai.NearestWalkable(lantai.transform.TransformPoint(lantai.Layout.AreaCenter(lantai.Layout.Room(ruangan).Area)));
        Object.FindFirstObjectByType<PlayerMovement>().Teleport(tujuan, Quaternion.identity);
    }

    [UnityTest]
    public IEnumerator RuanganMemberitahuAdaTidaknyaKunci()
    {
        RunSession.NewGame(26);
        yield return Muat();
        yield return TungguTiba();
        AngelAI.Instance.StopHunt();
        var lantai = FloorBuilder.Instance;
        var catatan = RoomScout.Instance;
        var label = Object.FindFirstObjectByType<ZoneLabel>();
        Assert.AreEqual(7, catatan.Total);
        Assert.AreEqual(3, lantai.KeyRooms.Distinct().Count());
        Assert.AreEqual(0, catatan.Checked, "lobi tidak dihitung");
        foreach (var r in lantai.Layout.Rooms.Where(r => r.Type != RoomType.Lobi))
            Assert.AreEqual(RoomStatus.Unseen, catatan.Status(r.Type));

        var kosong = lantai.Layout.Rooms.First(r => r.Type != RoomType.Lobi && !lantai.KeyRooms.Contains(r.Type)).Type;
        Masuk(kosong);
        yield return null;
        yield return null;
        Assert.AreEqual(kosong, catatan.Current);
        Assert.AreEqual(RoomStatus.Empty, catatan.Status(kosong));
        Assert.AreEqual("Tidak ada kunci di sini", label.detailText.text);
        Assert.AreEqual(1, catatan.Checked);

        var kunci = lantai.KeysLeft.First();
        Masuk(kunci.Room);
        yield return null;
        yield return null;
        Assert.AreEqual(RoomStatus.HasKey, catatan.Status(kunci.Room));
        Assert.AreEqual("Ada kunci di ruangan ini", label.detailText.text);
        yield return new WaitForSeconds(0.4f);
        Assert.Greater(label.GetComponent<CanvasGroup>().alpha, 0.9f);
        var tempat = kunci.Room;
        kunci.Interact();
        yield return null;
        Assert.AreEqual(RoomStatus.KeyTaken, catatan.Status(tempat));
        Assert.AreEqual(2, lantai.KeysLeft.Count());
    }

    [UnityTest]
    public IEnumerator TabletTerangkatMenampilkanTempatLaluMatiSetelahKunciKetiga()
    {
        RunSession.NewGame(27);
        yield return Muat();
        yield return TungguTiba();
        AngelAI.Instance.StopHunt();
        var tablet = Object.FindFirstObjectByType<PhoneController>();
        var peta = Object.FindFirstObjectByType<TabletMap>();
        var kamera = Object.FindFirstObjectByType<MinimapCamera>().GetComponent<Camera>();
        yield return null;
        Assert.IsFalse(tablet.Visible);
        Assert.IsFalse(kamera.enabled, "peta digambar padahal tablet tertutup");
        tablet.SendMessage("TogglePhone");
        yield return new WaitForSeconds(0.6f);
        Assert.IsTrue(tablet.device.gameObject.activeInHierarchy);
        Assert.IsTrue(kamera.enabled);
        Assert.AreEqual("Lobi Lift", peta.placeText.text);
        Assert.AreEqual("0/7", peta.checkedText.text);
        Assert.AreEqual(0.75f, (float)kamera.targetTexture.width / kamera.targetTexture.height, 0.001f, "peta gepeng");
        var kunci = FloorBuilder.Instance.KeysLeft.First();
        Masuk(kunci.Room);
        yield return null;
        yield return null;
        yield return null;
        Assert.AreEqual("Ada kunci di ruangan ini", peta.detailText.text);
        Assert.AreEqual("1/7", peta.checkedText.text);

        // Saat pemain tidak bisa bergerak, tablet turun dulu lalu kembali.
        Assert.IsTrue(tablet.IsOpen);
        Object.FindFirstObjectByType<PlayerMovement>().Frozen = true;
        yield return new WaitForSeconds(0.6f);
        Assert.IsFalse(tablet.Visible);
        Object.FindFirstObjectByType<PlayerMovement>().Frozen = false;
        yield return new WaitForSeconds(0.6f);
        Assert.IsTrue(tablet.Visible);

        for (int i = 0; i < 3; i++) RunSession.Current.TakeKey();
        yield return new WaitForSeconds(0.6f);
        Assert.IsFalse(tablet.Visible);
        tablet.SendMessage("TogglePhone");
        yield return null;
        Assert.IsFalse(tablet.IsOpen);
        Assert.IsTrue(Teks("Tabletmu mati"));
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
