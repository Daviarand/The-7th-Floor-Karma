using System.Collections;
using TMPro;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Lapisan di atas gambar cutscene: teks dialog, layar hitam, dan bilah film di atas dan bawah.</summary>
    public class CutsceneScreen : MonoBehaviour
    {
        public CanvasGroup black, words;
        public TMP_Text speaker, line;
        [Tooltip("Muncul di tengah layar hitam")] public TMP_Text center;
        public RectTransform topBar, bottomBar;
        [Tooltip("Lama teks muncul dan menghilang")] public float fade = 0.35f;

        float barHeight, bars = 1f;

        /// <summary>0 gambar terlihat, 1 hitam penuh.</summary>
        public float Black { get => black.alpha; set => black.alpha = value; }

        /// <summary>Teks yang sedang terbaca; kosong jika tidak ada.</summary>
        public string Showing => words.alpha > 0.5f ? line.text : "";

        void Awake()
        {
            barHeight = topBar.sizeDelta.y;
            words.alpha = 0f;
            center.text = "";
        }

        /// <summary>Lama teks bertahan, supaya sempat dibaca tanpa tergesa.</summary>
        public static float ReadingTime(string text) => Mathf.Max(2f, 0.9f + text.Length * 0.052f);

        /// <param name="who">null untuk narasi.</param>
        public IEnumerator Say(string who, string text, float hold = 0f)
        {
            speaker.text = who ?? "";
            line.text = text;
            yield return Alpha(words, 1f, fade);
            yield return new WaitForSeconds(hold > 0f ? hold : ReadingTime(text));
            yield return Alpha(words, 0f, fade);
        }

        public IEnumerator Fade(float to, float seconds) => Alpha(black, to, seconds);

        /// <summary>Bilah film menyingkir saat pemain boleh bergerak sendiri.</summary>
        public IEnumerator Bars(float to, float seconds)
        {
            float from = bars;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                SetBars(Mathf.SmoothStep(from, to, t / seconds));
                yield return null;
            }
            SetBars(to);
        }

        void SetBars(float amount)
        {
            bars = amount;
            topBar.anchoredPosition = new Vector2(0, barHeight * (1f - amount));
            bottomBar.anchoredPosition = new Vector2(0, -barHeight * (1f - amount));
        }

        public void Clear()
        {
            words.alpha = 0f;
            center.text = "";
        }

        static IEnumerator Alpha(CanvasGroup group, float to, float seconds)
        {
            float from = group.alpha;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }
            group.alpha = to;
        }
    }
}
