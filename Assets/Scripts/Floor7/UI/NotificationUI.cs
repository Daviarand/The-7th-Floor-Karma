using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Pesan di layar. Pesan diantrekan supaya tidak ada yang terlewat.</summary>
    public class NotificationUI : MonoBehaviour
    {
        public static NotificationUI Instance { get; private set; }

        public TMP_Text messageText;
        public TMP_Text objectiveText;
        public TMP_Text promptText;

        [Header("Tampilan, boleh kosong")]
        [Tooltip("Memudar masuk dan keluar bersama pesan")] public CanvasGroup messageGroup;
        [Tooltip("Petunjuk beserta alas gelapnya")] public CanvasGroup promptGroup;
        [Tooltip("Kotak tombol di kiri petunjuk")] public GameObject promptKey;
        public TMP_Text promptKeyText;

        const float FadeIn = 0.25f, FadeOut = 0.5f;

        readonly Queue<(string text, float seconds)> queue = new Queue<(string, float)>();
        string current = "";
        float hideAt, shownAt;
        string prompt;

        void Awake() => Instance = this;

        void Start()
        {
            messageText.text = current;
            SetPrompt("");
            Fade();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            Advance();
            Fade();
        }

        void Fade()
        {
            if (messageGroup == null) return;
            messageGroup.alpha = current == "" ? 0f
                : Mathf.Min(Mathf.Clamp01((Time.time - shownAt) / FadeIn), Mathf.Clamp01((hideAt - Time.time) / FadeOut));
        }

        void Advance()
        {
            if (current != "" && Time.time < hideAt) return;
            if (queue.Count > 0)
            {
                var next = queue.Dequeue();
                current = next.text;
                shownAt = Time.time;
                hideAt = Time.time + next.seconds;
                messageText.text = current;
            }
            else if (current != "")
            {
                current = "";
                messageText.text = "";
            }
        }

        public void Show(string message, float seconds = 3f)
        {
            // Pesan yang sama tidak perlu menumpuk saat tombol ditekan berulang kali.
            if (current == message) { hideAt = Mathf.Max(hideAt, Time.time + seconds); return; }
            foreach (var q in queue) if (q.text == message) return;
            queue.Enqueue((message, seconds));
        }

        /// <summary>Pesan mendesak: langsung tampil, lalu antrean dilanjutkan.</summary>
        public void ShowNow(string message, float seconds = 3f)
        {
            if (current != message) shownAt = Time.time;
            current = message;
            hideAt = Time.time + seconds;
            messageText.text = message;
        }

        /// <summary>Membuang pesan lama yang sudah tidak berlaku.</summary>
        public void Clear()
        {
            queue.Clear();
            current = "";
            messageText.text = "";
        }

        public void SetObjective(string text) => objectiveText.text = text;

        public void SetPrompt(string text)
        {
            if (prompt == text) return;
            prompt = text;
            if (promptGroup != null) promptGroup.alpha = text == "" ? 0f : 1f;
            // "E - Buka pintu" menjadi kotak tombol E dan tulisan "Buka pintu".
            bool hasKey = promptKey != null && text.Length > 4 && text.Substring(1, 3) == " - ";
            if (promptKey != null) promptKey.SetActive(hasKey);
            if (hasKey) promptKeyText.text = text.Substring(0, 1);
            promptText.text = hasKey ? text.Substring(4) : text;
        }
    }
}
