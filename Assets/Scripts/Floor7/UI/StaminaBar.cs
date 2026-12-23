using UnityEngine;
using UnityEngine.UI;

namespace SeventhFloor
{
    /// <summary>Garis stamina hanya terlihat saat tidak penuh.</summary>
    [RequireComponent(typeof(Slider), typeof(CanvasGroup))]
    public class StaminaBar : MonoBehaviour
    {
        Slider slider;
        CanvasGroup group;
        float fullSince;

        void Awake()
        {
            slider = GetComponent<Slider>();
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
        }

        void Update()
        {
            if (slider.value < slider.maxValue) fullSince = Time.time;
            group.alpha = Mathf.MoveTowards(group.alpha, Time.time - fullSince < 0.6f && Time.time > 1f ? 1f : 0f, Time.deltaTime * 3f);
        }
    }
}
