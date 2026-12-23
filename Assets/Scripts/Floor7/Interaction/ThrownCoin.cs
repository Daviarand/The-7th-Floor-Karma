using UnityEngine;

namespace SeventhFloor
{
    /// <summary>
    /// Koin yang dilempar. Benturan pertama memancing Angel; sesudahnya koin memantul,
    /// berputar di lantai, lalu lenyap.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class ThrownCoin : MonoBehaviour
    {
        public AudioSource source;
        public AudioClip landClip;
        [Tooltip("Koin berputar sebelum rebah")] public AudioClip settleClip;
        [Tooltip("Lingkaran bunyi yang melebar dari titik jatuh")] public Ripple ripplePrefab;
        public float fadeAfter = 4f;
        public float maxLifetime = 8f;
        [Tooltip("Plafon tidak punya collider, jadi batasnya dijaga di sini")] public float ceiling = 2.85f;

        const float ShrinkSeconds = 0.5f;

        Rigidbody body;
        Vector3 fullSize;
        int bounces;
        float nextClink, vanishAt;
        bool settled;

        /// <summary>Kapan koin terakhir jatuh, untuk menjelaskan reaksi Angel.</summary>
        public static float LastLanded { get; private set; } = float.NegativeInfinity;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            fullSize = transform.localScale;
            vanishAt = Time.time + maxLifetime;
        }

        public static Vector3 BounceOffCeiling(Vector3 position, Vector3 velocity, float ceiling) =>
            position.y < ceiling || velocity.y <= 0f ? velocity : new Vector3(velocity.x * 0.7f, -velocity.y * 0.4f, velocity.z * 0.7f);

        void FixedUpdate() => body.linearVelocity = BounceOffCeiling(body.position, body.linearVelocity, ceiling);

        void Update()
        {
            float left = vanishAt - Time.time;
            if (left <= 0f) Destroy(gameObject);
            else if (left < ShrinkSeconds) transform.localScale = fullSize * (left / ShrinkSeconds);
        }

        void OnCollisionEnter(Collision collision)
        {
            float force = collision.relativeVelocity.magnitude;
            if (bounces == 0)
            {
                LastLanded = Time.time;
                vanishAt = Time.time + fadeAfter;
                Play(landClip, 1f, 1f);
                var contact = collision.GetContact(0);
                if (ripplePrefab != null) Instantiate(ripplePrefab, contact.point + contact.normal * 0.03f, Quaternion.LookRotation(-contact.normal));
                Noise.Emit(transform.position, Noise.Coin);
            }
            else if (Time.time >= nextClink && force > 0.6f)
                Play(landClip, Mathf.Clamp01(force / 6f) * 0.7f, 1f + bounces * 0.06f);
            else if (!settled && force <= 0.6f)
            {
                settled = true;
                Play(settleClip, 0.6f, 1f);
            }
            nextClink = Time.time + 0.07f;
            bounces++;
        }

        void Play(AudioClip clip, float volume, float pitch)
        {
            if (source == null || clip == null) return;
            source.pitch = pitch;
            source.PlayOneShot(clip, volume);
        }
    }
}
