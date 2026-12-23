using UnityEngine;
using UnityEngine.UI;

namespace SeventhFloor
{
    /// <summary>Tepi layar memerah dari arah Angel mendekat selama ia tidak terlihat.</summary>
    public class DangerEdges : MonoBehaviour
    {
        public Image left, right, behind;
        [Range(0, 1)] public float strongest = 0.58f;

        float level;

        void Update()
        {
            var angel = AngelAI.Instance;
            float threat = angel == null ? 0f : angel.Threat;
            level = Mathf.MoveTowards(level, threat, Time.deltaTime * 3f);
            float angle = angel == null ? 0f : angel.ThreatAngle * Mathf.Deg2Rad;
            // Semakin dekat, denyutnya semakin cepat.
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * Mathf.Lerp(5f, 12f, level));
            Apply(left, -Mathf.Sin(angle) * pulse);
            Apply(right, Mathf.Sin(angle) * pulse);
            Apply(behind, -Mathf.Cos(angle) * pulse);
        }

        void Apply(Image edge, float amount)
        {
            var c = edge.color;
            c.a = Mathf.Clamp01(amount) * level * strongest;
            edge.color = c;
        }
    }
}
