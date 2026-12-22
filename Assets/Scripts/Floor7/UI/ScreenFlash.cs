using UnityEngine;
using UnityEngine.UI;

namespace SeventhFloor
{
    /// <summary>Kilatan warna di seluruh layar, misalnya merah saat terluka.</summary>
    [RequireComponent(typeof(Image))]
    public class ScreenFlash : MonoBehaviour
    {
        public float peak = 0.6f;
        public float fadeSeconds = 1.2f;

        Image image;
        float alpha;

        void Awake()
        {
            image = GetComponent<Image>();
            Apply();
        }

        public void Flash()
        {
            alpha = peak;
            Apply();
        }

        void Update()
        {
            if (alpha <= 0f) return;
            alpha = Mathf.Max(0f, alpha - peak / fadeSeconds * Time.deltaTime);
            Apply();
        }

        void Apply()
        {
            var c = image.color;
            c.a = alpha;
            image.color = c;
        }
    }
}
