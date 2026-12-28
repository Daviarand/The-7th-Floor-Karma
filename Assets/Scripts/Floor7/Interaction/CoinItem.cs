using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Koin karma: di lantai diambil dengan disentuh, di dalam perabot dengan E.</summary>
    public class CoinItem : MonoBehaviour, IInteractable
    {
        public Transform model;
        public float spinSpeed = 90f;

        [Tooltip("Berada di dalam perabot")] public bool stored;

        bool taken;

        public string Prompt => "E - Ambil koin";
        public bool CanInteract => stored && !taken;

        void Update()
        {
            if (model != null && !stored) model.Rotate(0, spinSpeed * Time.deltaTime, 0, Space.World);
        }

        void OnTriggerEnter(Collider other)
        {
            if (!taken && other.CompareTag("Player")) Take();
        }

        public void Interact()
        {
            if (CanInteract) Take();
        }

        void Take()
        {
            taken = true;
            RunSession.Current.TakeCoin();
            Destroy(gameObject);
        }
    }
}
