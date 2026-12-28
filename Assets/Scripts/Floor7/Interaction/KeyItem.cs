using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Kunci lift, tergeletak di dalam perabot.</summary>
    public class KeyItem : MonoBehaviour, IInteractable
    {
        bool taken;

        /// <summary>Ruangan tempat kunci ini diletakkan.</summary>
        public RoomType Room { get; set; }

        public string Prompt => "E - Ambil kunci";
        public bool CanInteract => !taken;

        public void Interact()
        {
            if (taken) return;
            taken = true;
            gameObject.SetActive(false);
            Destroy(gameObject);
            RunSession.Current.TakeKey();
        }
    }
}
