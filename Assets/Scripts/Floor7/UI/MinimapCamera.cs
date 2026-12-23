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
    int normalMask;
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
        normalMask = mapCam.cullingMask;
        if (playerTarget == null) playerTarget = GameObject.FindGameObjectWithTag("Player").transform;
    }

    void LateUpdate()
    {
        UpdateInterference();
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
            mapCam.cullingMask = normalMask;
            mapCam.backgroundColor = backgroundColor;
            return;
        }
        if (open && !explained && Interference > 0.1f)
        {
            explained = true;
            NotificationUI.Instance.Show("Sinyal terganggu... ia dekat");
        }
        if (Time.time < nextGlitch) return;
        nextGlitch = Time.time + Random.Range(0.04f, 0.14f);
        bool blank = Random.value < Interference * 0.7f;
        mapCam.cullingMask = blank ? 0 : normalMask;
        mapCam.backgroundColor = blank ? Color.white * Random.Range(0.05f, 0.5f) : backgroundColor;
        jitter = new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f)) * (Interference * 3f);
    }
}
