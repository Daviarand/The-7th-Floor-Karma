using SeventhFloor;
using UnityEngine;

/// <summary>
/// Kamera peta di HP. Peta ikut berputar, jadi arah depan pemain selalu di atas layar.
/// Gambarnya rusak saat Angel dekat.
/// </summary>
public class MinimapCamera : MonoBehaviour
{
    public Transform playerTarget;
    public float height = 20f;
    public float viewSize = 10f;
    public Color backgroundColor = Color.black;
    public RenderTexture targetTexture;

    [Header("Gangguan sinyal")]
    public PhoneController phone;
    public AudioSource staticSource;
    public float interferenceDistance = 12f;
    public float worstDistance = 4f;

    Camera mapCam;
    Texture2D noise;
    bool blank;
    float nextGlitch;
    Vector3 jitter;
    bool explained;

    /// <summary>0 bersih, 1 rusak total.</summary>
    public float Interference { get; private set; }

    void Start()
    {
        mapCam = GetComponent<Camera>();
        mapCam.orthographic = true;
        mapCam.orthographicSize = viewSize;
        mapCam.clearFlags = CameraClearFlags.SolidColor;
        mapCam.backgroundColor = backgroundColor;
        mapCam.nearClipPlane = 1f;
        mapCam.farClipPlane = height + 5f;
        mapCam.targetTexture = targetTexture;
        noise = new Texture2D(64, 64, TextureFormat.RGB24, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
        var dots = new Color[64 * 64];
        for (int i = 0; i < dots.Length; i++) dots[i] = Color.white * (Random.value * 0.6f);
        noise.SetPixels(dots);
        noise.Apply();
        if (playerTarget == null) playerTarget = GameObject.FindGameObjectWithTag("Player").transform;
    }

    void OnDestroy()
    {
        if (noise != null) Destroy(noise);
    }

    void LateUpdate()
    {
        UpdateInterference();
        // Bintik statis seperti TV tanpa sinyal menggantikan gambar peta.
        mapCam.enabled = !blank;
        if (blank && targetTexture != null)
            Graphics.Blit(noise, targetTexture, new Vector2(1f, 1.6f), new Vector2(Random.value, Random.value));
        var p = playerTarget.position + jitter;
        transform.SetPositionAndRotation(new Vector3(p.x, height, p.z), Quaternion.Euler(90f, playerTarget.eulerAngles.y, 0f));
    }

    void UpdateInterference()
    {
        float distance = AngelAI.Instance != null ? AngelAI.Instance.DistanceToPlayer : float.PositiveInfinity;
        Interference = Mathf.InverseLerp(interferenceDistance, worstDistance, distance);
        bool open = phone != null && phone.IsOpen;
        if (staticSource != null) staticSource.volume = open ? Interference * 0.6f : 0f;

        if (Interference <= 0f)
        {
            jitter = Vector3.zero;
            blank = false;
            return;
        }
        if (open && !explained && Interference > 0.1f)
        {
            explained = true;
            NotificationUI.Instance.Show("Sinyal terganggu... ia dekat");
        }
        if (Time.time < nextGlitch) return;
        nextGlitch = Time.time + Random.Range(0.04f, 0.14f);
        blank = Random.value < Interference * 0.7f;
        jitter = new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f)) * (Interference * 3f);
    }
}
