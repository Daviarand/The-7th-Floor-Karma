using System.Collections;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>
    /// Akhir cerita. Lift terbuka ke kamar dari cutscene pembuka, kini malam. Pemain berjalan sendiri ke arah Ibu.
    /// Tidak dijelaskan apakah ia benar-benar bebas.
    /// </summary>
    public class EndingDirector : CutsceneDirector
    {
        public LiftCabin cabin;
        public MotherPose mother;
        public AudioSource crying;
        public EndingWalker walker;
        [Tooltip("Pemain berhenti saat sedekat ini dengan Ibu (m)")] public float reach = 1.55f;
        public ResultView result;
        public CutsceneSkip skip;
        public AudioClip bell, doors, breath;

        /// <summary>Pemain sedang berjalan sendiri.</summary>
        public bool Playable => walker.enabled;

        protected override void Awake()
        {
            base.Awake();
            walker.enabled = false;
        }

        protected override IEnumerator Story()
        {
            cabin.Open(0f);
            cabin.Press(true);
            cabin.indicator.text = "2";
            Shot("lift");
            StartCoroutine(cabin.Motor(1f, 0.5f));
            yield return screen.Fade(0f, 1.4f);
            yield return cabin.Travel(1.3f, "1", "LD");
            StartCoroutine(cabin.Motor(0f, 0.7f));
            yield return screen.Say("Aku", "Lantai dasar...", 1.6f);
            Sound(bell);
            yield return Wait(0.9f);
            Sound(doors, 0.6f);
            crying.Play();
            yield return cabin.Slide(1f, 2.2f);
            yield return Wait(0.8f);

            StopMoving();
            Take();
            yield return screen.Bars(0f, 1f);
            float idle = 0f;
            bool told = false;
            while (Distance() > reach)
            {
                idle += Time.deltaTime;
                if (!told && idle > 7f && walker.Walked < 0.5f)
                {
                    told = true;
                    StartCoroutine(screen.Say(null, "Dekati Ibu"));
                }
                yield return null;
            }
            yield return Meet();
        }

        float Distance()
        {
            var d = mother.transform.position - walker.transform.position;
            d.y = 0f;
            return d.magnitude;
        }

        /// <summary>Kamera berpindah ke pemain di tempat yang sama, jadi peralihannya tidak terlihat.</summary>
        void Take()
        {
            var eye = view.transform;
            walker.transform.rotation = Quaternion.Euler(0, eye.eulerAngles.y, 0);
            eye.SetParent(walker.transform, true);
            eye.localPosition = walker.view.localPosition;
            eye.localRotation = Quaternion.identity;
            walker.view = eye;
            walker.enabled = true;
        }

        IEnumerator Meet()
        {
            walker.enabled = false;
            StartCoroutine(screen.Bars(1f, 1.2f));
            var eye = view.transform;
            Quaternion from = eye.rotation, to = Quaternion.LookRotation(mother.head.position + Vector3.up * 0.05f - eye.position);
            StartCoroutine(Focus());
            for (float t = 0; t < 1.6f; t += Time.deltaTime)
            {
                eye.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0, 1, t / 1.6f));
                yield return null;
            }
            yield return screen.Say("Aku", "Bu...", 1.5f);
            // Tangisnya terhenti. Tidak ada suara apa pun sampai lift berbunyi.
            float weeping = mother.weeping, volume = crying.volume;
            StartCoroutine(Ambience(0f, 0.7f));
            for (float t = 0; t < 0.6f; t += Time.deltaTime)
            {
                mother.weeping = Mathf.Lerp(weeping, 0f, t / 0.6f);
                crying.volume = Mathf.Lerp(volume, 0f, t / 0.6f);
                yield return null;
            }
            mother.weeping = crying.volume = 0f;
            yield return Wait(1.9f);
            Sound(breath, 0.5f);
            for (float t = 0; t < 2.4f; t += Time.deltaTime)
            {
                mother.turn = Mathf.SmoothStep(0, 1, t / 3.4f);
                yield return null;
            }
            screen.Black = 1f;
            effects.Stop();
            yield return Wait(1.8f);
        }

        /// <summary>Pandangan menyempit pelan ke Ibu sampai layar gelap.</summary>
        IEnumerator Focus()
        {
            float from = view.fieldOfView;
            for (float t = 0; t < 9f; t += Time.deltaTime)
            {
                view.fieldOfView = Mathf.Lerp(from, 34f, Mathf.SmoothStep(0, 1, t / 9f));
                yield return null;
            }
        }

        // Dilewati atau tidak, lift selalu berbunyi sekali lagi sebelum hasilnya tampil.
        protected override IEnumerator AfterLeaving()
        {
            walker.enabled = false;
            crying.Stop();
            skip.gameObject.SetActive(false);
            screen.Clear();
            effects.volume = 1f;
            Sound(bell);
            yield return new WaitForSecondsRealtime(0.25f);
            screen.center.text = "7";
            yield return new WaitForSecondsRealtime(2.6f);
            screen.center.text = "";
            yield return new WaitForSecondsRealtime(0.8f);
            result.Show();
        }
    }
}
