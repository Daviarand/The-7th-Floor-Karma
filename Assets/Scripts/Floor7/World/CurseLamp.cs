using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Satu lampu plafon yang bisa berganti menjadi lentera berapi saat kutukan menyebar.</summary>
    public class CurseLamp : MonoBehaviour
    {
        public Light source;
        public GameObject electric;
        public Renderer glow;
        public GameObject fire;
        public ParticleSystem flames;
        public Color fireColor = new Color(1f, 0.52f, 0.2f);
        public float fireIntensity = 11f;
        [Tooltip("Tinggi cahaya saat menjadi lentera")] public float fireHeight = 2.25f;

        Color electricColor;
        float electricIntensity, electricHeight, seed;

        public bool IsFire { get; private set; }
        /// <summary>Sudah mati sejak awal putaran dan tidak pernah menyala lagi.</summary>
        public bool Dead { get; private set; }
        /// <summary>0 padam, 1 normal. Diatur LampEffects untuk kedipan dan pemadaman.</summary>
        public float Level { get; set; } = 1f;

        void Awake()
        {
            electricColor = source.color;
            electricIntensity = source.intensity;
            electricHeight = source.transform.localPosition.y;
            seed = Random.value * 100f;
            fire.SetActive(false);
        }

        public void Kill(Material darkGlass)
        {
            Dead = true;
            glow.sharedMaterial = darkGlass;
        }

        public void SetFire(bool on)
        {
            if (IsFire == on) return;
            IsFire = on;
            electric.SetActive(!on);
            fire.SetActive(on);
            source.color = on ? fireColor : electricColor;
            source.transform.localPosition = new Vector3(0, on ? fireHeight : electricHeight, 0);
        }

        void LateUpdate()
        {
            float level = Dead ? 0f : Level;
            if (IsFire) level *= 0.72f + 0.28f * Mathf.PerlinNoise(Time.time * 6f, seed) + 0.12f * Mathf.PerlinNoise(Time.time * 17f, seed);
            source.intensity = (IsFire ? fireIntensity : electricIntensity) * level;
            if (!IsFire) return;
            // Api ikut hilang saat padam atau saat lampu dimatikan karena jauh.
            bool burning = source.enabled && !Dead && Level > 0.05f;
            if (burning != flames.isEmitting)
            {
                if (burning) flames.Play();
                else flames.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }
}
