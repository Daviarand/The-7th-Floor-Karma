using System.Collections;
using SeventhFloor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Mengatur jalannya satu putaran dan memberi tahu pemain setiap ada perubahan.</summary>
[DefaultExecutionOrder(-200)]
public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("UI")]
    public StoryPanel storyPanel;
    public HudView view;
    public ControlsHint controlsHUD;
    public CanvasGroup hud;
    public CanvasGroup canvasTransition;
    public ScreenFlash hurtFlash;

    [Header("Objek Terkait")]
    public PhoneController phoneScript;
    public PhoneInbox inbox;
    public AngelAI angel;
    public PlayerMovement playerScript;
    public CameraShake cameraShake;
    public Jumpscare jumpscare;
    public AngelGrab grab;

    [Header("Suara")]
    public AudioSource sfxSource;
    public AudioSource bgmSource;
    public AudioClip bgmNormal;
    public AudioClip sfxKoin;
    public AudioClip sfxKunci;
    public AudioClip sfxGempa;
    public AudioClip sfxTerluka;
    public AudioClip sfxKetahuan;
    public AudioClip jumpscareSound;
    public AudioClip sfxElevatorDown;
    public AudioClip sfxElevatorBell;
    [Range(0f, 5f)] public float volumeJumpscare = 1f;

    [Header("Waktu")]
    public float elevatorDuration = 4f;
    public float bellDuration = 1.5f;
    public float fadeDuration = 2f;
    [Tooltip("Layar hitam sesudah jumpscare")] public float blackAfterJumpscare = 1.4f;
    public string interludeScene = "OutroCutscene";
    public string endingScene = "EndingScene";

    [Header("Cerita")]
    [TextArea(2, 5)] public string[] introLoop0 =
    {
        "Kepalaku sakit sekali... Di mana aku sekarang?",
        "Aku menekan lantai dasar... kenapa liftnya berhenti di lantai 7?",
        "Pintu lift ini terkunci. Ada tiga lubang kunci. Pasti ada di sekitar sini."
    };
    [TextArea(2, 5)] public string[] introLoop1 =
    {
        "Hah?! K-Kenapa aku kembali ke sini?!",
        "Pintunya terkunci lagi... Tidak mungkin!",
        "Lorongnya sama. Tapi kuncinya... tidak ada di tempat yang tadi."
    };
    [Tooltip("Saat mengulang putaran yang gagal")]
    [TextArea(2, 5)] public string[] retryLines =
    {
        "Tangannya dingin sekali... lalu aku terbangun di lift ini lagi.",
        "Semuanya sama. Hanya kuncinya yang berpindah."
    };
    [TextArea(2, 5)] public string[] introLoop2 =
    {
        "TIDAK! JANGAN DI SINI LAGI! KUMOHON!",
        "Aku minta maaf, Bu... Aku minta maaf...",
        "Tolong biarkan aku pergi... Aku tidak mau terjebak selamanya..."
    };
    [Tooltip("Pesan lama dari Ibu yang masuk ke HP setelah kunci pertama dan kedua")]
    [TextArea(1, 3)] public string[] oldMessages = { "Sudah makan, Nak?", "Ibu tunggu di depan lift ya. Hati-hati di jalan." };
    [Tooltip("Muncul sesuai urutan kunci yang diambil")]
    [TextArea(2, 5)] public string[] memories =
    {
        "Malam itu aku demam. Ibu tidak tidur sampai pagi, memegang tanganku.",
        "Cincin Ibu hilang dari jarinya. Besoknya, uang sekolahku lunas. Aku tidak pernah bertanya.",
        "Tanganku terangkat. Ibu tidak menghindar. Ia hanya menatapku... dan menangis."
    };

    RunState run;
    BlackoutDirector blackout;
    bool chaseExplained, grabExplained, blackoutExplained, coinExplained, throwExplained, slowExplained;
    float nextChaseSting;
    Coroutine grabbing;

    /// <summary>false selama layar tertutup transisi lift.</summary>
    public bool CanPause { get; private set; }

    static int Loop => RunSession.Loop;

    void Awake()
    {
        instance = this;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        // Terjadi saat MainScene dimainkan langsung dari editor, tanpa lewat menu.
        if (!RunSession.Started) RunSession.NewGame(Random.Range(1, int.MaxValue));
        SaveGame.Write();
        RunSession.BeginRun();
        run = RunSession.Current;
        run.KeyTaken += OnKeyTaken;
        run.CoinTaken += OnCoinTaken;
        run.CoinUsed += ShowCoins;
        run.LifeLost += OnLifeLost;
        run.Died += OnDied;
        run.Finished += OnFinished;
    }

    void OnDestroy()
    {
        run.KeyTaken -= OnKeyTaken;
        run.CoinTaken -= OnCoinTaken;
        run.CoinUsed -= ShowCoins;
        run.LifeLost -= OnLifeLost;
        run.Died -= OnDied;
        run.Finished -= OnFinished;
        // Kembali ke menu atau menutup game: waktunya ikut tersimpan, percobaannya diulang dari lift.
        SaveGame.Write();
    }

    void Update()
    {
        if (CanPause && !run.IsOver) RunSession.Elapsed += Time.deltaTime;
    }

    void Start()
    {
        if (bgmSource != null && bgmNormal != null)
        {
            bgmSource.clip = bgmNormal;
            bgmSource.loop = true;
            bgmSource.Play();
        }
        ShowCoins(0);
        view.SetLives(run.Lives, run.StartLives);
        view.SetKeys(0);
        NotificationUI.Instance.SetObjective("Cari 3 kunci untuk membuka lift");

        if (DevMode.Active) gameObject.AddComponent<DevPanel>();
        angel.Use(RunSession.Rules);
        var loop = RunSession.LoopRules;
        angel.SpeedScale = loop.AngelSpeed;
        // Rumah ini tidak pulih sepenuhnya dari putaran sebelumnya.
        CurseDirector.Instance.SetResidue(loop.Residue);
        FloorBuilder.Instance.GetComponent<LampEffects>().Kill(loop.DeadLamps, FloorBuilder.Instance.PlayerSpawn, RunSession.Seed);
        angel.StateChanged += OnAngelState;
        angel.Slowed += OnAngelSlowed;
        blackout = FloorBuilder.Instance.GetComponent<BlackoutDirector>();
        blackout.Warned += OnBlackoutWarning;

        var floor = FloorBuilder.Instance;
        playerScript.Teleport(floor.PlayerSpawn, floor.PlayerSpawnRotation);
        StartCoroutine(ArriveSequence());
    }

    IEnumerator ArriveSequence()
    {
        playerScript.Frozen = true;
        canvasTransition.alpha = 1f;
        PlaySfx(sfxElevatorDown);
        yield return new WaitForSeconds(elevatorDuration);
        PlaySfx(sfxElevatorBell);
        yield return new WaitForSeconds(bellDuration);
        yield return Fade(1f, 0f);
        canvasTransition.blocksRaycasts = false;

        CanPause = true;
        playerScript.Frozen = false;
        if (!DevMode.AngelStopped) angel.BeginHunt();
        controlsHUD.Show(RunSession.Attempt == 0 && Loop == 0);
        NotificationUI.Instance.Show("Cari 3 kunci untuk membuka lift", 5f);
        string loopNotice = RunSession.LoopRules.Notice;
        if (RunSession.Attempt == 0) NotificationUI.Instance.Show("Kuncinya disembunyikan di dalam perabot. Periksa laci dan lemari di tiap ruangan.", 6f);
        if (RunSession.Attempt > 0) NotificationUI.Instance.Show("Letak kunci berubah", 4f);
        if (loopNotice != "" && !RunSession.RepeatingLoop) NotificationUI.Instance.Show(loopNotice, 5f);
        storyPanel.Play(RunSession.RepeatingLoop ? retryLines : Loop == 0 ? introLoop0 : Loop == 1 ? introLoop1 : introLoop2);
    }

    IEnumerator Fade(float from, float to)
    {
        for (float t = 0; t < fadeDuration; t += Time.deltaTime)
        {
            canvasTransition.alpha = Mathf.Lerp(from, to, t / fadeDuration);
            yield return null;
        }
        canvasTransition.alpha = to;
    }

    void OnAngelState(AngelState state)
    {
        if (state != AngelState.Chase) return;
        if (Time.time >= nextChaseSting) PlaySfx(sfxKetahuan);
        nextChaseSting = Time.time + 8f;
        if (chaseExplained) return;
        chaseExplained = true;
        NotificationUI.Instance.ShowNow("Ia melihatmu! Lari, tatap dia, atau bersembunyi");
    }

    void OnAngelSlowed()
    {
        NotificationUI.Instance.ShowNow(slowExplained ? "Ia melambat" : "Koin itu memberatkan langkahnya. Ia melambat, menjauhlah!", slowExplained ? 1.5f : 4f);
        slowExplained = true;
    }

    void OnBlackoutWarning()
    {
        if (blackoutExplained) return;
        blackoutExplained = true;
        NotificationUI.Instance.ShowNow("Lampunya akan padam... saat gelap ia bisa bergerak");
    }

    void OnKeyTaken(int keys)
    {
        PlaySfx(sfxKunci);
        PlaySfx(sfxGempa);
        cameraShake.Shake(1.2f, 0.06f);
        FloorBuilder.Instance.GetComponent<LampEffects>().Flicker(1.5f);
        angel.SetKeys(keys);
        view.SetKeys(keys);
        if (keys <= memories.Length) storyPanel.Play(new[] { memories[keys - 1] });

        var ui = NotificationUI.Instance;
        ui.Clear();
        if (keys < RunState.KeysNeeded)
        {
            ui.ShowNow($"Kunci {keys}/{RunState.KeysNeeded}", 2f);
            ui.Show(keys == 1 ? "Dindingnya... retak" : "Rumah ini berubah menjadi batu");
            ui.Show("Langkahnya semakin cepat...");
            ui.SetObjective($"Cari {RunState.KeysNeeded - keys} kunci lagi");
            if (keys <= oldMessages.Length) StartCoroutine(OldMessage(oldMessages[keys - 1]));
            return;
        }
        phoneScript.ForceClosePhoneAndDisable();
        PlaySfx(sfxElevatorBell);
        // Angel langsung mengamuk, jadi perintah lari harus tampil paling dulu.
        ui.ShowNow("Lift terbuka. LARI!", 3f);
        ui.Show("Ia mengamuk dan tahu di mana kau berada");
        ui.Show("Tidak ada lagi tempat bersembunyi");
        ui.Show("HP-mu mati");
        ui.SetObjective("Lari ke lift!");
    }

    // Setelah kabar tentang kunci dan perubahan rumahnya selesai dibaca.
    IEnumerator OldMessage(string text)
    {
        yield return new WaitForSeconds(11f);
        inbox.Receive("Ibu", text, "00.07");
    }

    void ShowCoins(int coins) => view.SetCoins(coins);

    void OnCoinTaken(int coins)
    {
        PlaySfx(sfxKoin);
        ShowCoins(coins);
        if (!throwExplained)
        {
            throwExplained = true;
            NotificationUI.Instance.Show("Tahan G untuk membidik, lepas untuk melempar. Koin memperlambat Angel", 5f);
        }
        // Tidak memotong kenangan atau cerita yang sedang tampil.
        if (!coinExplained && Loop == 0 && !storyPanel.IsPlaying)
        {
            coinExplained = true;
            storyPanel.Play(new[] { "Koin emas? Rasanya hangat... seperti genggaman tangan Ibu." });
        }
    }

    void OnLifeLost(int lives)
    {
        view.SetLives(lives, run.StartLives);
        hurtFlash.Flash();
        if (lives <= 0) return;
        PlaySfx(sfxTerluka);
        PlaySfx(sfxKetahuan);
        cameraShake.Shake(0.6f, 0.08f);
        var eye = cameraShake.transform;
        var toAngel = angel.transform.position - eye.position;
        toAngel.y = 0f;
        bool behind = Vector3.Angle(Vector3.ProjectOnPlane(eye.forward, Vector3.up), toAngel) > 90f;
        NotificationUI.Instance.ShowNow($"{(behind ? "Ia menangkapmu dari belakang" : "Ia menangkapmu")}. Nyawa tersisa: {lives}", 4f);
        if (!grabExplained)
        {
            grabExplained = true;
            NotificationUI.Instance.Show("Tepi layar memerah dari arah ia mendekat. Menolehlah!", 5f);
        }
        if (grabbing != null)
        {
            StopCoroutine(grabbing);
            grab.Abort(canvasTransition);
        }
        grabbing = StartCoroutine(Grabbed());
    }

    IEnumerator Grabbed()
    {
        var hands = playerScript.GetComponent<PlayerInteractor>();
        playerScript.Frozen = true;
        CanPause = hands.enabled = false;
        NotificationUI.Instance.SetPrompt("");
        yield return grab.Play(angel, playerScript, canvasTransition, () =>
        {
            angel.Relocate(FloorBuilder.Instance.FarPointFrom(cameraShake.transform.position));
            angel.BeginHunt();
            playerScript.Frozen = false;
            CanPause = hands.enabled = true;
        });
        grabbing = null;
    }

    void OnDied()
    {
        if (grabbing != null) StopCoroutine(grabbing);
        grab.Abort(canvasTransition);
        RunSession.CountDeath();
        playerScript.Frozen = true;
        CanPause = false;
        angel.StopHunt();
        if (bgmSource != null) bgmSource.Stop();
        hud.alpha = 0f;
        StartCoroutine(DieAndRetry());
    }

    IEnumerator DieAndRetry()
    {
        yield return jumpscare.Play(angel.visual, () =>
        {
            if (sfxSource != null && jumpscareSound != null) sfxSource.PlayOneShot(jumpscareSound, volumeJumpscare);
        });
        yield return new WaitForSecondsRealtime(blackAfterJumpscare);
        RunSession.Retry();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void OnFinished()
    {
        playerScript.Frozen = true;
        CanPause = false;
        angel.StopHunt();
        StartCoroutine(LeaveByLift());
    }

    IEnumerator LeaveByLift()
    {
        PlaySfx(sfxElevatorDown);
        yield return Fade(0f, 1f);
        // Pemain kembali ke denah yang sama dengan letak kunci baru, sampai putaran terakhir.
        RunSession.Retry(escaped: true);
        SceneManager.LoadScene(RunSession.StoryDone ? endingScene : DevMode.Active ? SceneManager.GetActiveScene().name : interludeScene);
    }

    void PlaySfx(AudioClip clip)
    {
        if (sfxSource != null && clip != null) sfxSource.PlayOneShot(clip);
    }
}
