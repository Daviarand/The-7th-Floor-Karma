using UnityEngine;

/// <summary>Kamera peta di HP. Peta ikut berputar, jadi arah depan pemain selalu di atas layar.</summary>
public class MinimapCamera : MonoBehaviour
{
    public Transform playerTarget;
    public float height = 20f;
    public float viewSize = 10f;
    public Color backgroundColor = Color.black;
    public RenderTexture targetTexture;

    Camera mapCam;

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
        if (playerTarget == null) playerTarget = GameObject.FindGameObjectWithTag("Player").transform;
    }

    void LateUpdate()
    {
        var p = playerTarget.position;
        transform.SetPositionAndRotation(new Vector3(p.x, height, p.z), Quaternion.Euler(90f, playerTarget.eulerAngles.y, 0f));
    }
}
