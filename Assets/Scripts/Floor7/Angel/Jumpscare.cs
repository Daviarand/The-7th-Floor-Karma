using System;
using System.Collections;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>
    /// Adegan saat nyawa habis: gelap, Angel menangis di depan mata, lalu menerkam.
    /// Kamera hanya menggambar layer adegan ini, jadi dinding, pintu loker, dan lampu padam tidak menghalangi.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class Jumpscare : MonoBehaviour
    {
        public const string LayerName = "Jumpscare";

        [Header("Letak kepala dalam tiap pose, dari kaki Angel")]
        public Vector3 cryingHead = new Vector3(0, 1.9f, 0);
        public Vector3 attackHead = new Vector3(0, 1.9f, 0);

        [Header("Waktu")]
        public float silence = 0.45f;
        public float crying = 1.1f;
        public float gap = 0.18f;
        public float attack = 1.5f;

        [Header("Jarak wajah dari kamera")]
        public float cryingDistance = 1.35f;
        public float attackFrom = 1.1f;
        public float attackDistance = 0.4f;

        Camera cam;
        Light key;
        GameObject rig;
        Transform stand;
        DoctorVisual figure;

        public bool Playing { get; private set; }
        public bool Attacking { get; private set; }

        void Awake() => cam = GetComponent<Camera>();

        /// <param name="onAttack">Dipanggil tepat saat Angel menerkam, untuk suaranya.</param>
        public IEnumerator Play(DoctorVisual angel, Action onAttack)
        {
            Playing = true;
            Build(angel);
            yield return new WaitForSecondsRealtime(silence);

            Show("idle", 2.8f);
            for (float t = 0; t < crying; t += Time.unscaledDeltaTime)
            {
                Place(cryingHead, Mathf.Lerp(cryingDistance, cryingDistance - 0.2f, t / crying), Vector2.zero, 0f);
                yield return null;
            }
            rig.SetActive(false);
            yield return new WaitForSecondsRealtime(gap);

            Show("attack", 2.1f);
            Attacking = true;
            onAttack?.Invoke();
            for (float t = 0; t < attack; t += Time.unscaledDeltaTime)
            {
                float lunge = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.16f), 3f);
                float fade = 1f - t / attack;
                Place(attackHead, Mathf.Lerp(attackFrom, attackDistance, lunge),
                    UnityEngine.Random.insideUnitCircle * (0.018f * fade), UnityEngine.Random.Range(-3f, 3f) * fade);
                yield return null;
            }
            Attacking = false;
            Destroy(rig);
        }

        void Build(DoctorVisual angel)
        {
            int layer = LayerMask.NameToLayer(LayerName);
            cam.cullingMask = 1 << layer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            // Senter dan lampu ruangan akan membuat wajah sedekat ini putih polos.
            if (Flashlight.Instance != null) Flashlight.Instance.enabled = false;
            foreach (var c in FindObjectsByType<LightDistanceCuller>(FindObjectsSortMode.None)) c.enabled = false;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.enabled = false;

            rig = new GameObject("Adegan Jumpscare");
            rig.transform.SetParent(transform, false);
            rig.SetActive(false);
            stand = new GameObject("Angel").transform;
            stand.SetParent(rig.transform, false);
            var source = angel.transform;
            figure = Instantiate(angel, stand);
            figure.transform.localPosition = Vector3.Scale(source.localPosition, source.parent.lossyScale);
            figure.transform.localRotation = source.localRotation;
            figure.transform.localScale = source.lossyScale;
            foreach (var t in figure.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;

            key = new GameObject("Cahaya Wajah").AddComponent<Light>();
            key.transform.SetParent(rig.transform, false);
            key.type = LightType.Spot;
            key.range = 5f;
            key.spotAngle = 75f;
            key.color = new Color(1f, 0.95f, 0.88f);
            key.shadows = LightShadows.Soft;
            key.shadowNearPlane = 0.1f;
        }

        void Show(string pose, float intensity)
        {
            figure.GantiPose(pose);
            // Kubus pembatas mesh berkulit bisa meleset sedekat ini dan membuat wajahnya hilang.
            foreach (var r in figure.GetComponentsInChildren<SkinnedMeshRenderer>()) r.updateWhenOffscreen = true;
            key.intensity = intensity;
            rig.SetActive(true);
        }

        void Place(Vector3 head, float distance, Vector2 jitter, float roll)
        {
            var turn = Quaternion.Euler(0, 180f, roll);
            var face = new Vector3(jitter.x, jitter.y - 0.01f, distance);
            stand.localRotation = turn;
            stand.localPosition = face - turn * head;
            // Cahaya dari bawah samping: bayangan jatuh ke atas wajah.
            key.transform.localPosition = new Vector3(0.38f, -0.42f, Mathf.Max(0f, distance - 0.62f));
            key.transform.localRotation = Quaternion.LookRotation(face - key.transform.localPosition);
        }

        void OnDestroy()
        {
            if (rig != null) Destroy(rig);
        }
    }
}
