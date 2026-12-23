using TMPro;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Senter dengan baterai. Saat habis, tersisa cahaya redup layar HP.</summary>
    public class Flashlight : MonoBehaviour
    {
        public static Flashlight Instance { get; private set; }

        public Light lamp;
        public TMP_Text hud;
        public AudioSource source;
        public AudioClip clickClip;
        public KeyCode key = KeyCode.F;

        [Header("Senter")]
        public float intensity = 13f;
        public float range = 17f;
        public float angle = 60f;

        [Header("Cahaya HP saat baterai habis")]
        public float phoneIntensity = 1.6f;
        public float phoneRange = 6f;
        public float phoneAngle = 95f;

        bool warnedLow, warnedEmpty;
        int shownPercent = -1;

        public Battery Battery { get; } = new Battery();
        public bool IsOn { get; private set; }

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Toggle()
        {
            IsOn = !IsOn;
            if (source != null && clickClip != null) source.PlayOneShot(clickClip);
        }

        public void AddBattery(float amount)
        {
            Battery.Add(amount);
            warnedEmpty = false;
            if (!Battery.Low) warnedLow = false;
        }

        void Update()
        {
            if (Time.timeScale > 0f && !RunSession.Current.IsOver && Input.GetKeyDown(key)) Toggle();
            if (IsOn) Battery.Drain(Time.deltaTime);
            Announce();
            Apply();
        }

        void Announce()
        {
            int percent = Mathf.CeilToInt(Battery.Charge * 100f);
            if (hud != null && percent != shownPercent)
            {
                hud.text = $"SENTER: {percent}%";
                hud.color = Battery.Low ? new Color(1f, 0.45f, 0.35f) : Color.white;
            }
            shownPercent = percent;
            if (Battery.Empty && !warnedEmpty)
            {
                warnedEmpty = warnedLow = true;
                NotificationUI.Instance.ShowNow("Senter mati. Cari baterai");
            }
            else if (Battery.Low && !warnedLow)
            {
                warnedLow = true;
                NotificationUI.Instance.ShowNow("Baterai senter lemah");
            }
        }

        void Apply()
        {
            lamp.enabled = IsOn && !BlackoutDirector.IsDark;
            if (!lamp.enabled) return;
            bool empty = Battery.Empty;
            float level = empty ? phoneIntensity : intensity;
            // Meredup dan sesekali berkedip saat hampir habis.
            if (!empty && Battery.Low)
            {
                level *= Mathf.Lerp(0.35f, 0.8f, Battery.Charge / Battery.LowCharge);
                if (Mathf.PerlinNoise(Time.time * 9f, 0.3f) < 0.3f) level *= 0.3f;
            }
            lamp.intensity = level;
            lamp.range = empty ? phoneRange : range;
            lamp.spotAngle = empty ? phoneAngle : angle;
        }
    }
}
