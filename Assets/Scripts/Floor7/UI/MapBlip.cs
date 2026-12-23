using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SeventhFloor
{
    /// <summary>Satu tanda di peta tablet: gambar atau huruf, dengan nama di bawahnya.</summary>
    public class MapBlip : MonoBehaviour
    {
        public Image back, icon;
        public TMP_Text letter, label;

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
            label.rectTransform.anchoredPosition = new Vector2(0, marked ? -64f : 0f);
        }

        public void SetLabel(bool on) => label.enabled = on;
    }
}
