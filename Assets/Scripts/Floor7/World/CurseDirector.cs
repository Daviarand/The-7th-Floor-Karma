using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace SeventhFloor
{
    /// <summary>
    /// Menyebarkan kutukan batu setiap kali kunci diambil. Hanya tampilan, lampu, dan suara
    /// yang berubah; dinding, pintu, dan jalur tidak pernah disentuh.
    /// </summary>
    [RequireComponent(typeof(FloorBuilder), typeof(LampEffects))]
    public class CurseDirector : MonoBehaviour
    {
        public static CurseDirector Instance { get; private set; }
        public static readonly float[] Levels = { 0f, 0.3f, 0.62f, 1f };

        static readonly int CurseId = Shader.PropertyToID("_F7Curse");
        static readonly int CracksId = Shader.PropertyToID("_F7Cracks");

        public float transitionSeconds = 3f;
        [Tooltip("Pasca-proses dungeon; bobotnya mengikuti sebaran batu")] public Volume grade;

        LampEffects lamps;
        RunState run;
        Coroutine swap;

        public int Stage { get; private set; }
        /// <summary>Sebaran batu saat ini, 0 sampai 1.</summary>
        public float Level { get; private set; }
        public event Action<int> StageChanged;

        void Awake()
        {
            Instance = this;
            lamps = GetComponent<LampEffects>();
            run = RunSession.Current;
            run.KeyTaken += OnKeyTaken;
            SetResidue(0f);
            Show();
        }

        void Start() => ApplyWorld();

        void OnDestroy()
        {
            run.KeyTaken -= OnKeyTaken;
            Shader.SetGlobalFloat(CurseId, 0f);
            Shader.SetGlobalFloat(CracksId, 0f);
            if (Instance == this) Instance = null;
        }

        void OnKeyTaken(int keys) => SetStage(keys);

        /// <summary>Retakan yang tersisa dari putaran sebelumnya.</summary>
        public void SetResidue(float amount) => Shader.SetGlobalFloat(CracksId, Mathf.Clamp01(amount));

        public void SetStage(int stage, bool instant = false)
        {
            Stage = Mathf.Clamp(stage, 0, Levels.Length - 1);
            if (swap != null) StopCoroutine(swap);
            swap = null;
            if (instant)
            {
                Level = Levels[Stage];
                Show();
                ApplyWorld();
            }
            else swap = StartCoroutine(SwapBehindFlicker());
            StageChanged?.Invoke(Stage);
        }

        // Lampu dan puing berganti saat lampu berkedip karena gempa, supaya tidak terlihat muncul tiba-tiba.
        IEnumerator SwapBehindFlicker()
        {
            yield return new WaitForSeconds(0.5f);
            lamps.Dark = true;
            yield return new WaitForSeconds(0.12f);
            ApplyWorld();
            yield return new WaitForSeconds(0.12f);
            lamps.Dark = BlackoutDirector.IsDark;
            swap = null;
        }

        void ApplyWorld()
        {
            for (int i = 0; i < lamps.Lamps.Count; i++)
                lamps.Lamps[i].SetFire(Stage >= 3 || Stage == 2 && i % 2 == 0);
            foreach (var p in GetComponentsInChildren<CurseProp>(true)) p.Apply(Stage);
            foreach (var p in GetComponentsInChildren<CursePhoto>(true)) p.Apply(Stage);
        }

        void Update()
        {
            float target = Levels[Stage];
            if (Mathf.Approximately(Level, target)) return;
            Level = Mathf.MoveTowards(Level, target, Time.deltaTime * 0.35f * 3f / transitionSeconds);
            Show();
        }

        void Show()
        {
            Shader.SetGlobalFloat(CurseId, Level);
            if (grade != null) grade.weight = Level;
        }
    }
}
