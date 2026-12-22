using System.Collections;
using SeventhFloor;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Mengatur jalannya satu putaran dan memberi tahu pemain setiap ada perubahan.</summary>
[DefaultExecutionOrder(-200)]
public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("UI")]
    public StoryPanel storyPanel;
    public TMP_Text textKarma;
    public TMP_Text textHealth;
    public GameObject controlsHUD;
    public GameObject jumpscarePanel;
    public CanvasGroup canvasTransition;
    public ScreenFlash hurtFlash;

    [Header("Objek Terkait")]
    public PhoneController phoneScript;
    public EnemyAI enemyScript;
    public PlayerMovement playerScript;
    public CameraShake cameraShake;

    [Header("Suara")]
    public AudioSource sfxSource;
    public AudioSource bgmSource;
    public AudioClip bgmNormal;
    public AudioClip sfxKoin;
    public AudioClip sfxKunci;
    public AudioClip sfxGempa;
    public AudioClip sfxTerluka;
    public AudioClip jumpscareSound;
    public AudioClip sfxElevatorDown;
    public AudioClip sfxElevatorBell;
    [Range(0f, 5f)] public float volumeJumpscare = 1f;

    [Header("Waktu")]
    public float elevatorDuration = 4f;
    public float bellDuration = 1.5f;
    public float fadeDuration = 2f;
    public float controlsDuration = 10f;
    public float jumpscareDuration = 5f;
    public string outroScene = "OutroCutscene";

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
    [TextArea(2, 5)] public string[] introLoop2 =
    {
        "TIDAK! JANGAN DI SINI LAGI! KUMOHON!",
        "Aku minta maaf, Bu... Aku minta maaf...",
        "Tolong biarkan aku pergi... Aku tidak mau terjebak selamanya..."
    };
    [Tooltip("Muncul sesuai urutan kunci yang diambil")]
    [TextArea(2, 5)] public string[] memories =
    {
        "Malam itu aku demam. Ibu tidak tidur sampai pagi, memegang tanganku.",
        "Cincin Ibu hilang dari jarinya. Besoknya, uang sekolahku lunas. Aku tidak pernah bertanya.",
        "Tanganku terangkat. Ibu tidak menghindar. Ia hanya menatapku... dan menangis."
    };

    RunState run;

    static int LoopCount => PlayerPrefs.GetInt("LoopCount", 0);

    void Awake()
    {
        instance = this;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        // Terjadi saat MainScene dimainkan langsung dari editor, tanpa lewat menu.
        if (!RunSession.Started) RunSession.NewGame(Random.Range(1, int.MaxValue));
        RunSession.BeginRun();
        run = RunSession.Current;
        run.KeyTaken += OnKeyTaken;
        run.CoinTaken += OnCoinTaken;
        run.LifeLost += OnLifeLost;
        run.Died += OnDied;
        run.Finished += OnFinished;
    }

    void OnDestroy()
    {
        run.KeyTaken -= OnKeyTaken;
        run.CoinTaken -= OnCoinTaken;
        run.LifeLost -= OnLifeLost;
        run.Died -= OnDied;
        run.Finished -= OnFinished;
    }

    void Start()
    {
        if (bgmSource != null && bgmNormal != null)
        {
            bgmSource.clip = bgmNormal;
            bgmSource.loop = true;
            bgmSource.Play();
        }
        jumpscarePanel.SetActive(false);
        textKarma.text = "KOIN KARMA: 0";
        textHealth.text = $"NYAWA: {run.Lives}";
        NotificationUI.Instance.SetObjective("Cari 3 kunci untuk membuka lift");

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

        playerScript.Frozen = false;
        enemyScript.BeginHunt();
        controlsHUD.SetActive(true);
        NotificationUI.Instance.Show("Cari 3 kunci untuk membuka lift", 5f);
        storyPanel.Play(LoopCount == 0 ? introLoop0 : LoopCount == 1 ? introLoop1 : introLoop2);
        yield return new WaitForSeconds(controlsDuration);
        controlsHUD.SetActive(false);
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

    void OnKeyTaken(int keys)
    {
        PlaySfx(sfxKunci);
        PlaySfx(sfxGempa);
        cameraShake.Shake(1.2f, 0.06f);
        FloorBuilder.Instance.GetComponent<LampEffects>().Flicker(1.5f);
        enemyScript.SetKeys(keys);
        if (keys <= memories.Length) storyPanel.Play(new[] { memories[keys - 1] });

        var ui = NotificationUI.Instance;
        ui.Clear();
        ui.ShowNow($"Kunci {keys}/{RunState.KeysNeeded}", 2f);
        if (keys < RunState.KeysNeeded)
        {
            ui.Show("Langkahnya semakin cepat...");
            ui.SetObjective($"Cari {RunState.KeysNeeded - keys} kunci lagi");
            return;
        }
        phoneScript.ForceClosePhoneAndDisable();
        PlaySfx(sfxElevatorBell);
        ui.Show("Sinyal hilang");
        ui.Show("Lift terbuka. LARI!", 5f);
        ui.SetObjective("Lari ke lift!");
    }

    void OnCoinTaken(int coins)
    {
        PlaySfx(sfxKoin);
        textKarma.text = $"KOIN KARMA: {coins}";
        if (coins == 1 && LoopCount == 0)
            storyPanel.Play(new[] { "Koin emas? Rasanya hangat... seperti genggaman tangan Ibu." });
    }

    void OnLifeLost(int lives)
    {
        textHealth.text = $"NYAWA: {lives}";
        hurtFlash.Flash();
        if (lives <= 0) return;
        PlaySfx(sfxTerluka);
        cameraShake.Shake(0.5f, 0.12f);
        NotificationUI.Instance.ShowNow($"Nyawa tersisa: {lives}");
        enemyScript.Relocate(FloorBuilder.Instance.FarPointFrom(playerScript.transform.position));
    }

    void OnDied()
    {
        playerScript.Frozen = true;
        jumpscarePanel.SetActive(true);
        if (sfxSource != null && jumpscareSound != null) sfxSource.PlayOneShot(jumpscareSound, volumeJumpscare);
        if (bgmSource != null) bgmSource.Stop();
        StartCoroutine(RetryAfter(jumpscareDuration));
    }

    IEnumerator RetryAfter(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        RunSession.Retry();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void OnFinished()
    {
        playerScript.Frozen = true;
        enemyScript.StopHunt();
        StartCoroutine(LeaveByLift());
    }

    IEnumerator LeaveByLift()
    {
        PlaySfx(sfxElevatorDown);
        yield return Fade(0f, 1f);
        // Setelah outro, pemain kembali ke denah yang sama dengan letak kunci baru.
        RunSession.Retry();
        SceneManager.LoadScene(outroScene);
    }

    void PlaySfx(AudioClip clip)
    {
        if (sfxSource != null && clip != null) sfxSource.PlayOneShot(clip);
    }
}
