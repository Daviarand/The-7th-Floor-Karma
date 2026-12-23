using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Kedipan dan padamnya semua lampu, sebagai pertanda perubahan di lantai.</summary>
    public class LampEffects : MonoBehaviour
    {
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        readonly List<(Light light, float intensity)> lamps = new List<(Light, float)>();
        Material glow;
        Color glowColor, ambient;
        float flickerUntil, nextChange, flickerLevel = 1f, applied = 1f;

        public bool Dark { get; set; }

        void Awake() => ambient = RenderSettings.ambientLight;

        void OnDestroy()
        {
            RenderSettings.ambientLight = ambient;
            if (glow != null) Destroy(glow);
        }

        public void SetLamps(IEnumerable<Light> lights)
        {
            lamps.Clear();
            foreach (var l in lights) lamps.Add((l, l.intensity));
            // Satu salinan material untuk semua tudung lampu, supaya aset aslinya tidak ikut berubah.
            if (glow != null) Destroy(glow);
            glow = null;
            foreach (var shade in lamps.Select(l => l.light.transform.parent.GetComponentInChildren<Renderer>()))
            {
                if (shade == null) continue;
                if (glow == null)
                {
                    glow = new Material(shade.sharedMaterial);
                    glowColor = glow.GetColor(EmissionColor);
                }
                shade.sharedMaterial = glow;
            }
            applied = 1f;
        }

        public void Flicker(float seconds) => flickerUntil = Mathf.Max(flickerUntil, Time.time + seconds);

        void LateUpdate()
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
            foreach (var (light, intensity) in lamps) if (light != null) light.intensity = intensity * level;
            if (glow != null) glow.SetColor(EmissionColor, glowColor * level);
            RenderSettings.ambientLight = Dark ? ambient * 0.15f : ambient;
        }
    }
}
