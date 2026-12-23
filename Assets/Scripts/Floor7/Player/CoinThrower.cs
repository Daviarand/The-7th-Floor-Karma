using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Melempar koin karma untuk memancing Angel ke tempat lain.</summary>
    public class CoinThrower : MonoBehaviour
    {
        public Transform view;
        public ThrownCoin coinPrefab;
        public KeyCode key = KeyCode.G;
        public float speed = 11f;
        public float lift = 2f;

        PlayerMovement movement;

        void Awake() => movement = GetComponent<PlayerMovement>();

        void Update()
        {
            if (Input.GetKeyDown(key)) Throw();
        }

        public bool Throw()
        {
            if (Time.timeScale == 0f || RunSession.Current.IsOver) return false;
            if (movement != null && (movement.Frozen || movement.Hidden)) return false;
            if (!RunSession.Current.UseCoin())
            {
                NotificationUI.Instance.ShowNow("Tidak ada koin untuk dilempar", 1.5f);
                return false;
            }
            // Saat menempel ke dinding, koin tetap dimulai dari sisi pemain.
            float reach = 0.45f;
            if (Physics.Raycast(view.position, view.forward, out var hit, reach + 0.1f, ~0, QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(transform))
                reach = Mathf.Max(0f, hit.distance - 0.12f);
            var coin = Instantiate(coinPrefab, view.position + view.forward * reach, Random.rotation);
            foreach (var mine in GetComponentsInChildren<Collider>())
                Physics.IgnoreCollision(mine, coin.GetComponent<Collider>());
            coin.GetComponent<Rigidbody>().linearVelocity = view.forward * speed + Vector3.up * lift;
            return true;
        }
    }
}
