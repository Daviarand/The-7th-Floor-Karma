using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SeventhFloor
{
    /// <summary>Layar hasil setelah ending, lalu kredit, lalu kembali ke menu utama.</summary>
    public class ResultView : MonoBehaviour
    {
        public CanvasGroup results, credits;
        [Tooltip("Baris nama dan nilainya, dari atas ke bawah")] public TMP_Text[] names, values;
        public TMP_Text recordText, missingText;
        public CanvasGroup nextButton;
        public RectTransform creditRoll;
        public TMP_Text creditText;
        public float rollSpeed = 72f;
        public AudioSource music;
        public string menuScene = "MainMenuScene";

        bool leaving, rolling;

        public bool Shown { get; private set; }
        public bool NewRecord { get; private set; }

        void Awake()
        {
            foreach (var page in new[] { results, credits })
            {
                page.alpha = 0f;
                page.gameObject.SetActive(false);
            }
        }

        public void Show()
        {
            if (Shown) return;
            Shown = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            NewRecord = Records.Submit(RunSession.Difficulty, RunSession.Elapsed);
            SaveGame.Delete();
            var rows = Rows();
            for (int i = 0; i < names.Length; i++)
            {
                names[i].text = rows[i].name;
                values[i].text = rows[i].value;
            }
            float? best = Records.Best(RunSession.Difficulty);
            recordText.text = NewRecord ? "REKOR BARU" : best == null ? "" : $"Rekor {RunSession.Rules.Name}: {Records.Format(best.Value)}";
            int left = NoteLibrary.Count - RunSession.NotesFound.Count;
            missingText.text = left > 0 ? $"{left} catatan Ibu belum kau temukan." : "Semua catatan Ibu sudah kau baca.";
            StartCoroutine(Reveal());
        }

        static List<(string name, string value)> Rows() => new List<(string, string)>
        {
            ("WAKTU", Records.Format(RunSession.Elapsed)),
            ("KESULITAN", RunSession.Rules.Name),
            ("MATI", RunSession.Deaths == 0 ? "Tidak pernah" : $"{RunSession.Deaths} kali"),
            ("CATATAN IBU", $"{RunSession.NotesFound.Count} dari {NoteLibrary.Count}"),
        };

        IEnumerator Reveal()
        {
            results.gameObject.SetActive(true);
            nextButton.alpha = 0f;
            nextButton.interactable = nextButton.blocksRaycasts = false;
            var late = new List<TMP_Text>();
            for (int i = 0; i < names.Length; i++) { late.Add(names[i]); late.Add(values[i]); }
            late.Add(recordText);
            late.Add(missingText);
            foreach (var t in late) t.alpha = 0f;
            yield return Alpha(results, 1f, 0.8f);
            for (int i = 0; i < late.Count; i += 2)
            {
                for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.45f)
                {
                    late[i].alpha = late[i + 1].alpha = t;
                    yield return null;
                }
                late[i].alpha = late[i + 1].alpha = 1f;
            }
            nextButton.interactable = nextButton.blocksRaycasts = true;
            yield return Alpha(nextButton, 1f, 0.5f);
        }

        /// <summary>Tombol LANJUT.</summary>
        public void OpenCredits()
        {
            if (rolling) return;
            rolling = true;
            StartCoroutine(Roll());
        }

        IEnumerator Roll()
        {
            if (music != null) music.Play();
            yield return Alpha(results, 0f, 0.6f);
            results.gameObject.SetActive(false);
            credits.gameObject.SetActive(true);
            creditText.ForceMeshUpdate();
            float height = ((RectTransform)creditRoll.parent).rect.height, end = creditText.preferredHeight + height;
            creditRoll.anchoredPosition = Vector2.zero;
            yield return Alpha(credits, 1f, 0.6f);
            for (float y = 0; y < end; y += rollSpeed * Time.unscaledDeltaTime * (Input.GetKey(KeyCode.Space) ? 5f : 1f))
            {
                creditRoll.anchoredPosition = new Vector2(0, y);
                yield return null;
            }
            ToMenu();
        }

        /// <summary>Tombol MENU UTAMA.</summary>
        public void ToMenu()
        {
            if (leaving) return;
            leaving = true;
            SceneManager.LoadScene(menuScene);
        }

        static IEnumerator Alpha(CanvasGroup group, float to, float seconds)
        {
            float from = group.alpha;
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }
            group.alpha = to;
        }
    }
}
