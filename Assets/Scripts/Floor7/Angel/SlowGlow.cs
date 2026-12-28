using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Pendar emas di kaki dan badan Angel selama koin memperlambatnya. Meredup saat pengaruhnya habis.</summary>
    public class SlowGlow : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public AngelAI angel;
        public Light glow;
        public Renderer ring;
        public float brightness = 1.6f;

        MaterialPropertyBlock block;
        Color color;
        float shown;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            color = ring.sharedMaterial.GetColor(BaseColor);
            Apply();
        }

        void Update()
        {
            // Bertahan terang, lalu meredup di sepertiga akhir sebagai tanda ia akan kembali cepat.
            shown = Mathf.MoveTowards(shown, Mathf.Clamp01(angel.Slowness * 3f), Time.deltaTime * 5f);
            Apply();
        }

        void Apply()
        {
            glow.enabled = ring.enabled = shown > 0f;
            if (shown <= 0f) return;
            float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 6f);
            glow.intensity = brightness * shown * pulse;
            ring.transform.localScale = Vector3.one * (1.5f + 0.1f * Mathf.Sin(Time.time * 3f));
            block.SetColor(BaseColor, new Color(color.r, color.g, color.b, color.a * shown * pulse));
            ring.SetPropertyBlock(block);
        }
    }
}
