using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Koin karma: di lantai diambil dengan disentuh, di dalam perabot dengan E.</summary>
    public class CoinItem : MonoBehaviour, IInteractable
    {
        [Tooltip("Kilau sesekali supaya koin di lantai gelap terlihat")] public GameObject glint;

        bool stored, taken;

        /// <summary>Berada di dalam perabot.</summary>
        public bool Stored
        {
            get => stored;
            set
            {
                stored = value;
                glint.SetActive(!value);
            }
        }

        public string Prompt => "E - Ambil koin";
        public bool CanInteract => stored && !taken;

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
