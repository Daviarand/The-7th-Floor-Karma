using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SeventhFloor
{
    /// <summary>Daftar catatan di menu jeda. Yang belum ditemukan hanya tampil sebagai garis.</summary>
    public class NoteList : MonoBehaviour
    {
        [Tooltip("Urutannya sama dengan NoteLibrary.Rooms")] public Button[] rows;
        public TMP_Text countText;

        void Awake()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                var room = NoteLibrary.Rooms[i];
                rows[i].onClick.AddListener(() => NoteReader.Instance.Show(room));
            }
        }

        void OnEnable()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                bool found = RunSession.NotesFound.Contains(NoteLibrary.Rooms[i]);
                rows[i].interactable = found;
                rows[i].GetComponent<MenuButton>().label.text = found ? RoomScout.NameOf(NoteLibrary.Rooms[i]) : "\u2014";
            }
            countText.text = $"{RunSession.NotesFound.Count} dari {NoteLibrary.Count} ditemukan";
        }
    }
}
