using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SeventhFloor
{
    /// <summary>Satu tanda di peta HP: gambar atau huruf, dengan nama di bawahnya.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class MapBlip : MonoBehaviour
    {
        public Image back, icon;
        public TMP_Text letter, label;

        CanvasGroup group;

        public void Show(Sprite sprite, string mark, string name, Color color, Color labelColor)
        {
            bool marked = sprite != null || mark != "";
            back.enabled = marked;
            icon.enabled = sprite != null;
            icon.sprite = sprite;
            icon.color = color;
            letter.text = mark;
            letter.color = color;
            label.text = name;
            label.color = labelColor;
            // Tanpa gambar, namanya berada tepat di tengah ruangan.
            label.rectTransform.anchoredPosition = new Vector2(0, marked ? -72f : 0f);
        }

        public void SetAlpha(float alpha)
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            group.alpha = alpha;
        }
    }
}
