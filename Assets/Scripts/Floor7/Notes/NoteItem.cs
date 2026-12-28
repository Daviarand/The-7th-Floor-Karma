using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Catatan ibu di dalam perabot. Dibaca sekali, lalu bisa dibuka lagi dari menu jeda.</summary>
    public class NoteItem : MonoBehaviour, IInteractable
    {
        bool taken;

        public RoomType Room { get; set; }
        public bool CanInteract => !taken;
        public string Prompt => "E - Baca catatan";

        public void Interact()
        {
            if (taken) return;
            taken = true;
            RunSession.NotesFound.Add(Room);
            NoteReader.Instance.Show(Room);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
