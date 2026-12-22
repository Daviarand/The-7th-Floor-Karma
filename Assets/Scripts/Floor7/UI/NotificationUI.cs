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

        readonly Queue<(string text, float seconds)> queue = new Queue<(string, float)>();
        string current = "";
        float hideAt;

        void Awake() => Instance = this;

        void Start()
        {
            messageText.text = current;
            promptText.text = "";
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (current != "" && Time.time < hideAt) return;
            if (queue.Count > 0)
            {
                var next = queue.Dequeue();
                current = next.text;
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
            if (promptText.text != text) promptText.text = text;
        }
    }
}
