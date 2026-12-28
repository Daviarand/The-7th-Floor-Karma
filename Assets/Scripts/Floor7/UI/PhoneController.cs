using SeventhFloor;
using UnityEngine;

/// <summary>
/// HP di tangan pemain: terangkat dari bawah layar saat dibuka, ikut berayun saat berjalan,
/// dan turun sendiri saat tangannya dibutuhkan untuk hal lain.
/// </summary>
public class PhoneController : MonoBehaviour
{
    public KeyCode key = KeyCode.M, otherKey = KeyCode.Tab;
    [Tooltip("HP beserta tangan, anak dari kamera")] public Transform device;
    [Tooltip("Pergeseran dari posisi terangkat ke posisi tersimpan")] public Vector3 stowedOffset = new Vector3(0.05f, -0.26f, 0.02f);
    public Vector3 stowedTilt = new Vector3(38f, -14f, -18f);
    public float raiseSeconds = 0.32f;
    [Tooltip("Besar ayunan saat berjalan dan menoleh")] public float motion = 1f;
    [Tooltip("Cahaya layar; terangnya mengikuti layar")] public Light[] glows;
    public AudioSource source;
    public AudioClip raiseClip;
    [Tooltip("Lama layarnya berkedip sebelum mati")] public float dyingSeconds = 0.9f;
    [Tooltip("Tidak bisa dibuka lagi setelah kunci ketiga")] public bool isSignalLost;

    PlayerMovement movement;
    CoinThrower thrower;
    Transform view;
    Vector3 restPosition, lastPosition;
    Quaternion restRotation, lastView;
    Vector2 sway;
    float raised, stride, walking;
    float[] glowPower;
    float dyingUntil;

    /// <summary>Pemain ingin HP-nya terbuka.</summary>
    public bool IsOpen { get; private set; }
    /// <summary>HP terlihat, termasuk selama bergerak naik atau turun.</summary>
    public bool Visible => raised > 0f;

    /// <summary>Layarnya sedang berkedip sebelum mati untuk selamanya.</summary>
    public bool Dying => isSignalLost && Time.time < dyingUntil;

    void Awake()
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        movement = player.GetComponent<PlayerMovement>();
        thrower = player.GetComponent<CoinThrower>();
        view = device.parent;
        restPosition = device.localPosition;
        restRotation = device.localRotation;
        lastPosition = movement.transform.position;
        lastView = view.rotation;
        glowPower = new float[glows.Length];
        for (int i = 0; i < glows.Length; i++) glowPower[i] = glows[i].intensity;
        device.gameObject.SetActive(false);
    }

    void Update()
    {
        if (Time.timeScale > 0f && (Input.GetKeyDown(key) || Input.GetKeyDown(otherKey))) TogglePhone();
    }

    public void TogglePhone()
    {
        if (RunSession.Current.IsOver) return;
        if (isSignalLost)
        {
            NotificationUI.Instance.ShowNow("HP-mu mati", 1.5f);
            return;
        }
        IsOpen = !IsOpen;
        if (source != null && raiseClip != null) source.PlayOneShot(raiseClip, IsOpen ? 0.5f : 0.3f);
    }

    /// <summary>Dipanggil saat kunci ketiga diambil.</summary>
    public void ForceClosePhoneAndDisable()
    {
        isSignalLost = true;
        dyingUntil = Time.time + (Visible ? dyingSeconds : 0f);
    }

    bool HandsBusy => movement.Frozen || movement.Hidden || thrower != null && thrower.Aiming;

    // Setelah kamera bergerak, supaya ayunannya tidak tertinggal satu frame.
    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        if (isSignalLost && !Dying) IsOpen = false;
        raised = Mathf.MoveTowards(raised, IsOpen && !HandsBusy ? 1f : 0f, dt / raiseSeconds);
        if (device.gameObject.activeSelf != Visible) device.gameObject.SetActive(Visible);

        var moved = movement.transform.position - lastPosition;
        moved.y = 0f;
        lastPosition = movement.transform.position;
        var turn = Quaternion.Inverse(lastView) * view.rotation;
        lastView = view.rotation;
        if (!Visible) { sway = Vector2.zero; return; }

        float speed = Mathf.Min(moved.magnitude / dt, 6f);
        walking = Mathf.Lerp(walking, speed / 6f, dt * 8f);
        stride += speed * dt * 2.6f;
        var push = new Vector2(Mathf.DeltaAngle(0f, turn.eulerAngles.y), Mathf.DeltaAngle(0f, turn.eulerAngles.x)) / (dt * 60f);
        sway = Vector2.Lerp(sway, Vector2.ClampMagnitude(push, 5f), dt * 9f);

        // Sedikit melewati posisi akhirnya lalu kembali, seperti tangan sungguhan.
        float t = raised - 1f;
        float ease = 1f + 2.2f * t * t * t + 1.2f * t * t;
        var bob = new Vector3(Mathf.Sin(stride) * 0.0045f, -Mathf.Abs(Mathf.Cos(stride)) * 0.006f, 0f) * walking
            + new Vector3(0f, Mathf.Sin(Time.time * 1.5f) * 0.0008f, 0f);
        device.localPosition = restPosition + stowedOffset * (1f - ease) + (bob + new Vector3(-sway.x, sway.y, 0f) * 0.0016f) * motion;
        device.localRotation = Quaternion.Euler(stowedTilt * (1f - ease)) * restRotation
            * Quaternion.Euler(sway.y * 0.5f, -sway.x * 0.6f, Mathf.Sin(stride) * 0.9f * walking);
        for (int i = 0; i < glows.Length; i++) glows[i].intensity = glowPower[i] * raised * (Dying && Random.value < 0.6f ? 0.1f : 1f);
    }
}
