using System.Linq;
using TMPro;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Menampilkan satu catatan di depan layar. Waktu berhenti selama dibaca.</summary>
    public class NoteReader : MonoBehaviour
    {
        static readonly KeyCode[] CloseKeys = { KeyCode.E, KeyCode.Escape, KeyCode.Space, KeyCode.Return, KeyCode.Mouse0 };

        public static NoteReader Instance { get; private set; }

        public CanvasGroup page;
        public RectTransform paper;
        public TMP_Text bodyText, placeText, countText;
        public AudioSource source;
        public AudioClip paperClip;

        PlayerMovement player;
        int openedAt;
        bool stoppedTime;

        /// <summary>Catatan sedang terbuka, jadi tombol lain harus diabaikan.</summary>
        public static bool IsOpen => Instance != null && Instance.page.gameObject.activeSelf;

        void Awake()
        {
            Instance = this;
            page.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Show(RoomType room)
        {
            bodyText.text = NoteLibrary.TextFor(room);
            placeText.text = RoomScout.NameOf(room);
            countText.text = $"Catatan Ibu {RunSession.NotesFound.Count}/{NoteLibrary.Count}";
            page.gameObject.SetActive(true);
            page.alpha = 0f;
            openedAt = Time.frameCount;
            // Dari menu jeda, waktunya memang sudah berhenti dan tetap begitu setelah ditutup.
            stoppedTime = Time.timeScale > 0f;
            if (stoppedTime)
            {
                Time.timeScale = 0f;
                if (player == null) player = FindFirstObjectByType<PlayerMovement>();
                if (player != null) player.enabled = false;
            }
            if (source != null && paperClip != null) source.PlayOneShot(paperClip);
        }

        public void Close()
        {
            if (!IsOpen) return;
            page.gameObject.SetActive(false);
            if (!stoppedTime) return;
            Time.timeScale = 1f;
            if (player != null) player.enabled = true;
        }

        // Setelah semua Update, supaya tombol penutupnya tidak ikut dipakai untuk hal lain.
        void LateUpdate()
        {
            if (!IsOpen) return;
            page.alpha = Mathf.MoveTowards(page.alpha, 1f, Time.unscaledDeltaTime * 5f);
            paper.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, page.alpha);
            if (Time.frameCount > openedAt && CloseKeys.Any(Input.GetKeyDown)) Close();
        }
    }
}
