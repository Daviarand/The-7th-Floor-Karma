using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SeventhFloor
{
    /// <summary>Tombol teks: saat disorot, tulisannya menyala dan bergeser, dengan garis merah di kirinya.</summary>
    public class MenuButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public TMP_Text label;
        public Graphic mark;
        public Color normal = new Color(0.78f, 0.75f, 0.7f, 0.75f), lit = Color.white;
        public float shift = 14f;

        float amount;
        bool over;
        Vector2 rest;

        void Awake() => rest = label.rectTransform.anchoredPosition;

        void OnEnable() { over = false; amount = 0f; Apply(); }

        public void OnPointerEnter(PointerEventData e) => over = true;
        public void OnPointerExit(PointerEventData e) => over = false;

        void Update()
        {
            float target = over ? 1f : 0f;
            if (Mathf.Approximately(amount, target)) return;
            // Menu jeda menghentikan waktu, jadi dipakai waktu nyata.
            amount = Mathf.MoveTowards(amount, target, Time.unscaledDeltaTime * 7f);
            Apply();
        }

        void Apply()
        {
            label.color = Color.Lerp(normal, lit, amount);
            label.rectTransform.anchoredPosition = rest + Vector2.right * (shift * amount);
            if (mark != null) mark.canvasRenderer.SetAlpha(amount);
        }
    }
}
