using UnityEngine;

namespace SeventhFloor
{
    public class Battery
    {
        public const float FullSeconds = 180f, LowCharge = 0.2f;

        public float Charge { get; private set; } = 1f;
        public bool Low => Charge <= LowCharge;
        public bool Empty => Charge <= 0f;

        public void Drain(float seconds) => Charge = Mathf.Clamp01(Charge - seconds / FullSeconds);
        public void Add(float amount) => Charge = Mathf.Clamp01(Charge + amount);
    }
}
