using System;
using System.Collections;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Lampu padam sekejap. Selalu didahului bunyi listrik dan kedipan.</summary>
    [RequireComponent(typeof(LampEffects))]
    public class BlackoutDirector : MonoBehaviour
    {
        public static bool IsDark { get; private set; }

        public AudioSource audioSource;
        public AudioClip warningClip;

        LampEffects lamps;
        Coroutine routine;

        /// <summary>Dipanggil saat peringatan dimulai, sebelum lampu padam.</summary>
        public event Action Warned;

        void Awake() => lamps = GetComponent<LampEffects>();

        void OnDisable() => End();

        public void Trigger(float warningSeconds, float darkSeconds)
        {
            if (routine == null) routine = StartCoroutine(Run(warningSeconds, darkSeconds));
        }

        IEnumerator Run(float warningSeconds, float darkSeconds)
        {
            Warned?.Invoke();
            if (audioSource != null && warningClip != null) audioSource.PlayOneShot(warningClip);
            lamps.Flicker(warningSeconds);
            yield return new WaitForSeconds(warningSeconds);
            IsDark = lamps.Dark = true;
            yield return new WaitForSeconds(darkSeconds);
            End();
        }

        void End()
        {
            IsDark = lamps.Dark = false;
            routine = null;
        }
    }
}
