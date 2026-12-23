using SeventhFloor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Kamera peta di tablet. Peta ikut berputar, jadi arah depan pemain selalu di atas layar.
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
    [Tooltip("Bintik statis yang menutupi peta")] public RawImage staticImage;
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
        const int w = 225, h = 300;
        noise = new Texture2D(w, h, TextureFormat.RGB24, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat };
        var dots = new Color[w * h];
        // Baris terang dan gelap acak, seperti gambar digital yang sobek.
        for (int y = 0; y < h; y++)
        {
            float row = 0.35f + 0.65f * Mathf.PerlinNoise(0.3f, y * 0.11f);
            for (int x = 0; x < w; x++) dots[y * w + x] = new Color(0.8f, 0.92f, 1f) * (Random.value * 0.6f * row);
        }
        noise.SetPixels(dots);
        noise.Apply();
        if (staticImage != null) staticImage.texture = noise;
        if (playerTarget == null) playerTarget = GameObject.FindGameObjectWithTag("Player").transform;
    }

    void OnDestroy()
    {
        if (noise != null) Destroy(noise);
    }

    void LateUpdate()
    {
        UpdateInterference();
        // Peta hanya digambar selama tabletnya terlihat.
        mapCam.enabled = phone == null || phone.Visible;
        if (staticImage != null)
        {
            staticImage.color = new Color(1, 1, 1, blank ? 0.96f : Interference * 0.35f);
            if (Interference > 0f) staticImage.uvRect = new Rect(Random.value, Random.value, 1, 1);
        }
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
