using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SeventhFloor
{
    /// <summary>Suara latar tiap tahap kutukan, ditambah bunyi sesekali di sekitar pemain.</summary>
    public class Ambience : MonoBehaviour
    {
        [Serializable]
        public struct Stage
        {
            public AudioClip loop;
            [Range(0, 1)] public float volume;
            public AudioClip[] accents;
        }

        public Stage[] stages;
        public Vector2 accentInterval = new Vector2(9f, 22f);
        public float fadeSeconds = 3f;

        AudioSource[] loops;
        AudioSource accent;
        Transform listener;
        float nextAccent;

        static int Current => CurseDirector.Instance != null ? CurseDirector.Instance.Stage : 0;

        /// <summary>Tahap yang suaranya sedang paling keras.</summary>
        public int Loudest
        {
            get
            {
                int best = 0;
                for (int i = 1; i < loops.Length; i++) if (loops[i].volume > loops[best].volume) best = i;
                return best;
            }
        }

        void Start()
        {
            loops = new AudioSource[stages.Length];
            for (int i = 0; i < stages.Length; i++)
            {
                loops[i] = gameObject.AddComponent<AudioSource>();
                loops[i].clip = stages[i].loop;
                loops[i].loop = true;
                loops[i].volume = 0f;
                loops[i].Play();
            }
            accent = new GameObject("Bunyi Sesekali").AddComponent<AudioSource>();
            accent.transform.SetParent(transform, false);
            accent.spatialBlend = 1f;
            accent.rolloffMode = AudioRolloffMode.Linear;
            accent.maxDistance = 22f;
            nextAccent = Time.time + Random.Range(accentInterval.x, accentInterval.y);
        }

        void Update()
        {
            int stage = Current;
            for (int i = 0; i < loops.Length; i++)
                loops[i].volume = Mathf.MoveTowards(loops[i].volume, i == stage ? stages[i].volume : 0f, Time.deltaTime / fadeSeconds);

            if (Time.time < nextAccent) return;
            nextAccent = Time.time + Random.Range(accentInterval.x, accentInterval.y);
            var clips = stages[Mathf.Min(stage, stages.Length - 1)].accents;
            if (clips.Length == 0) return;
            if (listener == null)
            {
                var player = GameObject.FindGameObjectWithTag("Player");
                if (player == null) return;
                listener = player.transform;
            }
            var side = Random.insideUnitCircle.normalized * Random.Range(6f, 12f);
            accent.transform.position = listener.position + new Vector3(side.x, Random.Range(0f, 1.5f), side.y);
            accent.pitch = Random.Range(0.9f, 1.08f);
            accent.PlayOneShot(clips[Random.Range(0, clips.Length)]);
        }
    }
}
