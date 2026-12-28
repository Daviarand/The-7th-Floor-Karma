using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Daftar tombol: besar di awal permainan, lalu mengecil dan memudar tetapi tidak pernah hilang.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ControlsHint : MonoBehaviour
    {
        public float fullSeconds = 10f;
        public float shrinkSeconds = 0.8f;
        [Range(0, 1)] public float smallScale = 0.76f;
        [Range(0, 1)] public float smallAlpha = 0.7f;

        CanvasGroup group;
        float age;

        /// <param name="full">false bila pemain sudah pernah melihatnya, jadi langsung kecil.</param>
        public void Show(bool full)
        {
            group = GetComponent<CanvasGroup>();
            age = full ? 0f : fullSeconds + shrinkSeconds;
            gameObject.SetActive(true);
            Apply();
        }

        void Update()
        {
            if (age >= fullSeconds + shrinkSeconds) return;
            age += Time.deltaTime;
            Apply();
        }

        void Apply()
        {
            float k = Mathf.SmoothStep(0, 1, (age - fullSeconds) / shrinkSeconds);
            transform.localScale = Vector3.one * Mathf.Lerp(1f, smallScale, k);
            group.alpha = Mathf.Lerp(1f, smallAlpha, k);
        }
    }
}
