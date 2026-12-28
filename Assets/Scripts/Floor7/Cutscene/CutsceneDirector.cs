using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SeventhFloor
{
    /// <summary>Satu gerakan kamera, dari satu tempat ke tempat lain.</summary>
    [Serializable]
    public class ShotMark
    {
        public string name;
        public Vector3 from, to;
        public Quaternion fromLook = Quaternion.identity, toLook = Quaternion.identity;
        public float seconds = 8f, fov = 45f;
        [Tooltip("Goyangan kamera genggam, dalam derajat")] public float sway = 0.35f;
        [Tooltip("Jarak yang tajam (m); 0 berarti semuanya tajam")] public float focus;
        [Tooltip("Naik turunnya langkah kaki (m); 0 jika kamera tidak berjalan")] public float bob;
    }

    /// <summary>
    /// Menjalankan satu cutscene langsung di Unity. Ceritanya ditulis di Story(); melewati atau menyelesaikannya
    /// hanya bisa berpindah scene satu kali.
    /// </summary>
    public abstract class CutsceneDirector : MonoBehaviour
    {
        public static CutsceneDirector Current { get; private set; }

        public Camera view;
        public CutsceneScreen screen;
        public AudioSource effects, ambience;
        public ShotMark[] shots;
        public string nextScene = "MainScene";

        Coroutine moving;
        DepthOfField lens;
        float ambienceVolume;

        /// <summary>Nama gerakan kamera yang sedang berjalan.</summary>
        public string Moment { get; private set; } = "";
        public bool Leaving { get; private set; }

        protected abstract IEnumerator Story();

        protected virtual void Awake()
        {
            Current = this;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            ambienceVolume = ambience.volume;
            var volume = gameObject.AddComponent<Volume>();
            volume.priority = 10f;
            lens = volume.profile.Add<DepthOfField>(true);
            lens.focalLength.value = 60f;
            lens.aperture.value = 3.2f;
            lens.mode.value = DepthOfFieldMode.Off;
        }

        protected virtual void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        void Start()
        {
            screen.Black = 1f;
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            yield return Story();
            if (!Leaving) yield return Leave(0.8f);
        }

        /// <summary>Dipanggil CutsceneSkip.</summary>
        public virtual void Skip()
        {
            if (Leaving) return;
            StopAllCoroutines();
            StartCoroutine(Leave(0.5f));
        }

        protected IEnumerator Leave(float seconds)
        {
            Leaving = true;
            screen.words.alpha = 0f;
            float from = screen.Black, volume = ambience.volume, sound = effects.volume;
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = t / seconds;
                screen.Black = Mathf.Lerp(from, 1f, k);
                ambience.volume = volume * (1f - k);
                effects.volume = sound * (1f - k);
                yield return null;
            }
            screen.Black = 1f;
            ambience.volume = effects.volume = 0f;
            yield return AfterLeaving();
        }

        protected virtual IEnumerator AfterLeaving()
        {
            SceneManager.LoadScene(nextScene);
            yield break;
        }

        /// <summary>Kamera pindah ke gerakan lain. Ceritanya tidak menunggu gerakannya selesai.</summary>
        protected void Shot(string name)
        {
            var mark = shots.First(s => s.name == name);
            Moment = name;
            StopMoving();
            moving = StartCoroutine(Move(mark));
        }

        protected void StopMoving()
        {
            if (moving != null) StopCoroutine(moving);
            moving = null;
        }

        IEnumerator Move(ShotMark m)
        {
            view.fieldOfView = m.fov;
            lens.mode.value = m.focus > 0f ? DepthOfFieldMode.Bokeh : DepthOfFieldMode.Off;
            lens.focusDistance.value = Mathf.Max(0.1f, m.focus);
            float seed = m.name.Length * 7.3f, distance = Vector3.Distance(m.from, m.to);
            for (float t = 0; ; t += Time.deltaTime)
            {
                float x = Mathf.Clamp01(t / m.seconds);
                // Langkah kaki berkecepatan tetap; gerakan lain dimulai dan berhenti pelan.
                float k = m.bob > 0f ? x : x * x * (3f - 2f * x);
                float step = m.bob > 0f && x < 1f ? distance * x * Mathf.PI / 0.72f : 0f;
                view.transform.SetPositionAndRotation(
                    Vector3.Lerp(m.from, m.to, k) + Vector3.up * (Mathf.Abs(Mathf.Sin(step)) * m.bob) + view.transform.right * (Mathf.Cos(step) * m.bob * 0.35f * Mathf.Sign(m.bob)),
                    Quaternion.Slerp(m.fromLook, m.toLook, k) * Quaternion.Euler(Sway(t, seed) * m.sway, Sway(t, seed + 31f) * m.sway, Sway(t, seed + 67f) * m.sway * 0.4f));
                yield return null;
            }
        }

        static float Sway(float t, float seed) => (Mathf.PerlinNoise(t * 0.45f, seed) - 0.5f) * 2f + (Mathf.PerlinNoise(t * 1.7f, seed + 9f) - 0.5f) * 0.5f;

        protected void Sound(AudioClip clip, float volume = 1f)
        {
            if (clip != null) effects.PlayOneShot(clip, volume);
        }

        /// <summary>Suara latar menuju kenyaringan lain; 1 adalah kenyaringan awalnya.</summary>
        protected IEnumerator Ambience(float level, float seconds)
        {
            float from = ambience.volume, to = ambienceVolume * level;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                ambience.volume = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }
            ambience.volume = to;
        }

        protected static WaitForSeconds Wait(float seconds) => new WaitForSeconds(seconds);
    }
}
