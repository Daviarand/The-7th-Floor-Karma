using System.Collections;
using TMPro;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>
    /// Pesan yang masuk ke HP walau tidak ada layanan. HP bergetar, lalu pesannya
    /// menunggu di atas layar sampai pemain sempat membacanya.
    /// </summary>
    public class PhoneInbox : MonoBehaviour
    {
        public PhoneController phone;
        public RectTransform banner;
        public CanvasGroup group;
        public TMP_Text senderText, bodyText, timeText;
        public AudioSource source;
        public AudioClip buzzClip;
        [Tooltip("Lama pesan terlihat di layar yang terbuka")] public float seconds = 9f;

        Vector2 shownAt;
        Coroutine showing;

        /// <summary>Pesan yang belum selesai dibaca; null bila tidak ada.</summary>
        public string Waiting { get; private set; }

        void Awake()
        {
            shownAt = banner.anchoredPosition;
            group.alpha = 0f;
        }

        public void Receive(string sender, string text, string time)
        {
            if (phone.isSignalLost) return;
            senderText.text = sender;
            bodyText.text = text;
            timeText.text = time;
            Waiting = text;
            if (source != null && buzzClip != null) source.PlayOneShot(buzzClip);
            if (!phone.IsOpen) NotificationUI.Instance.Show("HP-mu bergetar. Ada pesan (M)", 4f);
            if (showing != null) StopCoroutine(showing);
            showing = StartCoroutine(Present());
        }

        IEnumerator Present()
        {
            float read = 0f, slide = 0f;
            while (read < seconds)
            {
                slide = Mathf.MoveTowards(slide, 1f, Time.deltaTime * 3f);
                Pose(slide);
                if (phone.Visible) read += Time.deltaTime;
                yield return null;
            }
            Waiting = null;
            while (slide > 0f)
            {
                slide = Mathf.MoveTowards(slide, 0f, Time.deltaTime * 3f);
                Pose(slide);
                yield return null;
            }
            showing = null;
        }

        void Pose(float amount)
        {
            float ease = Mathf.SmoothStep(0f, 1f, amount);
            group.alpha = ease;
            banner.anchoredPosition = shownAt + Vector2.up * (1f - ease) * 220f;
        }
    }
}
