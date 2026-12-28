using System;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>
    /// Koin yang dilempar. Kalau mengenai Angel, langkahnya melambat. Sesudah itu koin memantul,
    /// berputar di lantai, lalu lenyap.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class ThrownCoin : MonoBehaviour
    {
        public AudioSource source;
        public AudioClip landClip;
        [Tooltip("Koin berputar sebelum rebah")] public AudioClip settleClip;
        [Tooltip("Lingkaran cahaya yang melebar saat mengenai Angel")] public Ripple ripplePrefab;
        public float fadeAfter = 4f;
        public float maxLifetime = 8f;
        [Tooltip("Plafon tidak punya collider, jadi batasnya dijaga di sini")] public float ceiling = 2.85f;

        const float ShrinkSeconds = 0.5f;
        // Sedikit lebih lebar dari badannya, supaya lemparan yang hampir tepat tetap terasa adil.
        const float HitRadius = 0.6f, HitHeight = 2.2f, HitSpeed = 2f;

        Rigidbody body;
        Vector3 fullSize;
        int bounces;
        float nextClink, vanishAt;
        bool settled, hit;

        /// <summary>Titik benturan pertama tiap koin.</summary>
        public static event Action<Vector3> Landed;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            fullSize = transform.localScale;
            vanishAt = Time.time + maxLifetime;
        }

        public static Vector3 BounceOffCeiling(Vector3 position, Vector3 velocity, float ceiling) =>
            position.y < ceiling || velocity.y <= 0f ? velocity : new Vector3(velocity.x * 0.7f, -velocity.y * 0.4f, velocity.z * 0.7f);

        /// <summary>Apakah koin di titik ini mengenai Angel.</summary>
        public static bool Touches(Vector3 position)
        {
            if (AngelAI.Instance == null) return false;
            var d = position - AngelAI.Instance.transform.position;
            return d.x * d.x + d.z * d.z <= HitRadius * HitRadius && d.y >= -0.2f && d.y <= HitHeight;
        }

        void FixedUpdate()
        {
            body.linearVelocity = BounceOffCeiling(body.position, body.linearVelocity, ceiling);
            // Pantulan yang masih kencang tetap dihitung kena; koin yang tinggal menggelinding tidak.
            if (!hit && body.linearVelocity.sqrMagnitude > HitSpeed * HitSpeed && Touches(body.position)) HitAngel();
        }

        void HitAngel()
        {
            hit = true;
            var angel = AngelAI.Instance;
            var away = transform.position - angel.transform.position;
            away.y = 0f;
            body.linearVelocity = away.normalized * 1.5f + Vector3.up;
            Play(landClip, 1f, 0.8f);
            if (ripplePrefab != null) Instantiate(ripplePrefab, angel.transform.position + Vector3.up * 0.04f, Quaternion.Euler(90, 0, 0));
            vanishAt = Mathf.Min(vanishAt, Time.time + 1.2f);
            angel.Slow();
        }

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
                if (!hit) vanishAt = Time.time + fadeAfter;
                Play(landClip, 1f, 1f);
                Landed?.Invoke(transform.position);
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
