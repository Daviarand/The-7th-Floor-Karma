using System.Linq;
using UnityEngine;
using UnityEngine.Events;

namespace SeventhFloor
{
    /// <summary>Menampilkan petunjuk "Lewati" dan meneruskan cutscene saat tombolnya ditekan.</summary>
    public class CutsceneSkip : MonoBehaviour
    {
        static readonly KeyCode[] Keys = { KeyCode.Space, KeyCode.Return, KeyCode.KeypadEnter, KeyCode.Escape };

        public CanvasGroup hint;
        public UnityEvent onSkip = new UnityEvent();

        bool skipped;

        void Awake() => hint.alpha = 0f;

        void Update()
        {
            hint.alpha = Mathf.MoveTowards(hint.alpha, skipped ? 0f : 1f, Time.unscaledDeltaTime * 2f);
            if (Keys.Any(Input.GetKeyDown)) Skip();
        }

        public void Skip()
        {
            if (skipped) return;
            skipped = true;
            onSkip.Invoke();
        }
    }
}
