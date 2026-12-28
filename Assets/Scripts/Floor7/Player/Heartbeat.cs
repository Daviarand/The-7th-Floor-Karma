using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Detak jantung yang makin cepat dan keras saat Angel makin dekat.</summary>
    public class Heartbeat : MonoBehaviour
    {
        public AudioSource source;
        public AudioClip beat;
        public float maxDistance = 14f;
        public float slowest = 1.2f, fastest = 0.42f;

        float next;

        void Update()
        {
            var angel = AngelAI.Instance;
            if (angel == null || Time.time < next || RunSession.Current.IsOver) return;
            float near = 1f - Mathf.Clamp01(angel.DistanceToPlayer / maxDistance);
            if (near <= 0f) return;
            next = Time.time + Mathf.Lerp(slowest, fastest, near);
            source.PlayOneShot(beat, Mathf.Lerp(0.15f, 1f, near));
        }
    }
}
