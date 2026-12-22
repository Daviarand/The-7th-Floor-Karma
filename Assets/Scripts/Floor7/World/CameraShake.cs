using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Getaran kamera untuk gempa dan saat pemain terluka.</summary>
    public class CameraShake : MonoBehaviour
    {
        Vector3 origin;
        float duration, remaining, strength;

        void Awake() => origin = transform.localPosition;

        public void Shake(float seconds, float amount)
        {
            duration = remaining = seconds;
            strength = amount;
        }

        void LateUpdate()
        {
            if (remaining <= 0f) return;
            remaining -= Time.deltaTime;
            transform.localPosition = remaining > 0f
                ? origin + Random.insideUnitSphere * (strength * remaining / duration)
                : origin;
        }
    }
}
