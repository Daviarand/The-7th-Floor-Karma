using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Kedipan dan padamnya semua lampu, sebagai pertanda perubahan di lantai.</summary>
    public class LampEffects : MonoBehaviour
    {
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        List<CurseLamp> lamps = new List<CurseLamp>();
        Material glow;
        Color glowColor, ambient;
        float flickerUntil, nextChange, flickerLevel = 1f, applied = 1f;

        public bool Dark { get; set; }
        public IReadOnlyList<CurseLamp> Lamps => lamps;

        void Awake() => ambient = RenderSettings.ambientLight;

        void OnDestroy()
        {
            if (glow != null) Destroy(glow);
        }

        public void SetLamps(IEnumerable<Light> lights)
        {
            lamps = lights.Select(l => l.GetComponentInParent<CurseLamp>()).ToList();
            // Satu salinan material untuk semua kaca lampu, supaya aset aslinya tidak ikut berubah.
            if (glow != null) DestroyImmediate(glow);
            glow = new Material(lamps[0].glow.sharedMaterial);
            glowColor = glow.GetColor(EmissionColor);
            foreach (var l in lamps) l.glow.sharedMaterial = glow;
            applied = 1f;
        }

        public void Flicker(float seconds) => flickerUntil = Mathf.Max(flickerUntil, Time.time + seconds);

        void Update()
        {
            float level = 1f;
            if (Dark) level = 0f;
            else if (Time.time < flickerUntil)
            {
                if (Time.time >= nextChange)
                {
                    nextChange = Time.time + Random.Range(0.05f, 0.15f);
                    flickerLevel = Random.Range(0.05f, 1.1f);
                }
                level = flickerLevel;
            }
            if (Mathf.Approximately(level, applied)) return;
            applied = level;
            foreach (var l in lamps) if (l != null) l.Level = level;
            if (glow != null) glow.SetColor(EmissionColor, glowColor * level);
            RenderSettings.ambientLight = Dark ? ambient * 0.15f : ambient;
        }
    }
}
