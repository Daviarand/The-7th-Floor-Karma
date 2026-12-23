using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Koin yang dilempar: berbunyi sekali saat pertama kali jatuh, lalu hilang.</summary>
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class ThrownCoin : MonoBehaviour
    {
        public AudioSource source;
        public AudioClip landClip;
        public float fadeAfter = 1.5f;
        public float maxLifetime = 6f;
        [Tooltip("Plafon tidak punya collider, jadi batasnya dijaga di sini")] public float ceiling = 2.85f;

        Rigidbody body;
        bool landed;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            Destroy(gameObject, maxLifetime);
        }

        void FixedUpdate()
        {
            if (body.position.y < ceiling || body.linearVelocity.y <= 0f) return;
            var v = body.linearVelocity;
            body.linearVelocity = new Vector3(v.x * 0.7f, -v.y * 0.4f, v.z * 0.7f);
        }

        void OnCollisionEnter(Collision collision)
        {
            if (landed) return;
            landed = true;
            if (source != null && landClip != null) source.PlayOneShot(landClip);
            Noise.Emit(transform.position, Noise.Coin);
            Destroy(gameObject, fadeAfter);
        }
    }
}
