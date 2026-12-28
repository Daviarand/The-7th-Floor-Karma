using UnityEngine;

namespace SeventhFloor
{
    /// <summary>
    /// Melempar koin karma ke Angel untuk memperlambat langkahnya.
    /// Tombol ditahan untuk membidik, dilepas untuk melempar, klik kanan untuk batal.
    /// </summary>
    public class CoinThrower : MonoBehaviour
    {
        public Transform view;
        public ThrownCoin coinPrefab;
        public KeyCode key = KeyCode.G;
        public float speed = 12.5f;
        public float lift = 2.2f;

        [Header("Bidikan")]
        [Tooltip("Garis lintasan")] public LineRenderer arc;
        [Tooltip("Tanda titik jatuh")] public Transform marker;
        [Tooltip("Koin yang terlihat di tangan selama membidik")] public Transform held;
        public AudioSource source;
        public AudioClip throwClip;

        [Tooltip("Warna bidikan saat tepat ke Angel")] public Color onTarget = new Color(1f, 0.3f, 0.2f, 1f);

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        const int MaxPoints = 128;
        const float CoinRadius = 0.06f;

        readonly Vector3[] points = new Vector3[MaxPoints];
        readonly RaycastHit[] hits = new RaycastHit[8];
        PlayerMovement movement;
        float raised;
        Gradient plain, marked;
        Renderer ring;
        MaterialPropertyBlock block;
        Vector3 heldRest;

        public bool Aiming { get; private set; }
        /// <summary>Lemparan sekarang akan mengenai Angel.</summary>
        public bool OnTarget { get; private set; }
        /// <summary>Titik jatuh menurut bidikan terakhir.</summary>
        public Vector3 PredictedLanding { get; private set; }

        void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            if (held != null) heldRest = held.localPosition;
            block = new MaterialPropertyBlock();
            if (marker != null) ring = marker.GetComponent<Renderer>();
            if (arc != null)
            {
                plain = arc.colorGradient;
                marked = new Gradient();
                marked.SetKeys(new[] { new GradientColorKey(onTarget, 0), new GradientColorKey(onTarget, 1) }, plain.alphaKeys);
            }
            Show(false);
        }

        void OnDisable() => Cancel();

        bool CanThrow => Time.timeScale > 0f && !RunSession.Current.IsOver
            && (movement == null || !movement.Frozen && !movement.Hidden);

        void Update()
        {
            if (Input.GetKeyDown(key)) BeginAim();
            if (Aiming && (!CanThrow || Input.GetMouseButtonDown(1))) Cancel();
            if (Aiming && !Input.GetKey(key))
            {
                Cancel();
                Throw();
            }
        }

        // Setelah kamera bergerak, supaya garisnya tidak tertinggal satu frame.
        void LateUpdate()
        {
            raised = Mathf.MoveTowards(raised, Aiming ? 1f : 0f, Time.deltaTime * 6f);
            if (held != null)
            {
                held.gameObject.SetActive(raised > 0f);
                float ease = raised * raised * (3f - 2f * raised);
                held.localPosition = heldRest + Vector3.down * ((1f - ease) * 0.22f) + Vector3.up * (Mathf.Sin(Time.time * 2.2f) * 0.004f);
                held.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 1.6f) * 24f, 0);
            }
            if (Aiming) DrawArc();
        }

        public bool BeginAim()
        {
            if (!CanThrow) return false;
            if (RunSession.Current.Coins <= 0)
            {
                NotificationUI.Instance.ShowNow("Tidak ada koin untuk dilempar", 1.5f);
                return false;
            }
            Aiming = true;
            DrawArc();
            Show(true);
            return true;
        }

        public void Cancel()
        {
            Aiming = false;
            Show(false);
        }

        void Show(bool on)
        {
            if (arc != null) arc.enabled = on;
            if (marker != null) marker.gameObject.SetActive(on);
        }

        public bool Throw()
        {
            if (!CanThrow) return false;
            if (!RunSession.Current.UseCoin())
            {
                NotificationUI.Instance.ShowNow("Tidak ada koin untuk dilempar", 1.5f);
                return false;
            }
            var coin = Instantiate(coinPrefab, Origin(), view.rotation * Quaternion.Euler(90, 0, 0));
            foreach (var mine in GetComponentsInChildren<Collider>())
                Physics.IgnoreCollision(mine, coin.GetComponent<Collider>());
            var body = coin.GetComponent<Rigidbody>();
            body.linearVelocity = Velocity;
            body.maxAngularVelocity = 40f;
            body.angularVelocity = view.right * 26f + view.up * 3f;
            if (source != null && throwClip != null) source.PlayOneShot(throwClip);
            return true;
        }

        Vector3 Velocity => view.forward * speed + Vector3.up * lift;

        // Saat menempel ke dinding, koin tetap dimulai dari sisi pemain.
        Vector3 Origin()
        {
            const float reach = 0.45f;
            return FirstHit(view.position, view.forward * (reach + 0.1f), out var hit)
                ? view.position + view.forward * Mathf.Max(0f, hit.distance - 0.12f)
                : view.position + view.forward * reach;
        }

        bool FirstHit(Vector3 from, Vector3 move, out RaycastHit nearest)
        {
            nearest = default;
            bool found = false;
            int count = Physics.RaycastNonAlloc(from, move.normalized, hits, move.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (hits[i].transform.IsChildOf(transform) || found && hits[i].distance >= nearest.distance) continue;
                nearest = hits[i];
                found = true;
            }
            return found;
        }

        void DrawArc()
        {
            var p = Origin();
            var v = Velocity;
            // Garis dimulai dari koin di tangan, lalu perlahan menyatu dengan lintasan sebenarnya.
            var offset = held != null ? held.position - p : Vector3.zero;
            var normal = Vector3.up;
            int n = 0;
            OnTarget = false;
            // Langkah dan urutannya sama dengan mesin fisika, supaya tandanya tepat juga setelah memantul di plafon.
            float step = Time.fixedDeltaTime;
            while (n < MaxPoints)
            {
                float apart = 1f - Mathf.Clamp01(n * step / 0.45f);
                points[n] = p + offset * (apart * apart);
                n++;
                if (coinPrefab != null) v = ThrownCoin.BounceOffCeiling(p, v, coinPrefab.ceiling);
                v += Physics.gravity * step;
                var move = v * step;
                if (FirstHit(p, move, out var hit))
                {
                    p = hit.point + hit.normal * CoinRadius;
                    normal = hit.normal;
                    if (n < MaxPoints) points[n++] = p;
                    break;
                }
                p += move;
                if (!ThrownCoin.Touches(p)) continue;
                OnTarget = true;
                normal = (view.position - p).normalized;
                if (n < MaxPoints) points[n++] = p;
                break;
            }
            PredictedLanding = p;
            if (arc != null)
            {
                arc.positionCount = n;
                arc.SetPositions(points);
                arc.colorGradient = OnTarget ? marked : plain;
            }
            if (marker != null)
            {
                marker.position = p - normal * (CoinRadius - 0.015f);
                marker.rotation = Quaternion.LookRotation(-normal);
                marker.localScale = Vector3.one * ((OnTarget ? 0.8f : 0.5f) + 0.05f * Mathf.Sin(Time.time * 5f));
                if (OnTarget) block.SetColor(BaseColor, onTarget); else block.Clear();
                if (ring != null) ring.SetPropertyBlock(block);
            }
        }
    }
}
