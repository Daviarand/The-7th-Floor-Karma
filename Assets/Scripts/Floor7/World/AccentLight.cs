using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Cahaya kecil dari benda, misalnya TV atau lampu minyak. Ikut padam bersama lampu plafon.</summary>
    [RequireComponent(typeof(Light))]
    public class AccentLight : MonoBehaviour
    {
        public float maxDistance = 14f;
        [Tooltip("Seberapa kuat cahayanya bergetar")] public float flicker = 0.25f;
        public float flickerSpeed = 5f;
        [Tooltip("Layar atau nyala yang ikut mati")] public Renderer glow;

        Light source;
        LampEffects lamps;
        float intensity, seed;

        void Awake()
        {
            source = GetComponent<Light>();
            intensity = source.intensity;
            seed = Random.value * 50f;
        }

        void Start() => lamps = GetComponentInParent<LampEffects>();

        void Update()
        {
            // Setelah tamat, semua cahaya diatur adegan jumpscare.
            if (RunSession.Current == null || RunSession.Current.IsOver) return;
            bool lit = lamps == null || !lamps.Dark;
            if (glow != null) glow.enabled = lit;
            var viewer = Flashlight.Instance;
            source.enabled = lit && (viewer == null || (viewer.transform.position - transform.position).sqrMagnitude < maxDistance * maxDistance);
            if (source.enabled) source.intensity = intensity * (1f - flicker * Mathf.PerlinNoise(Time.time * flickerSpeed, seed) * 2f + flicker);
        }
    }
}
