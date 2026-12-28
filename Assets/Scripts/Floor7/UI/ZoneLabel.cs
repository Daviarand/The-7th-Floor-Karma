using TMPro;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Nama ruangan di pojok kanan bawah saat pemain masuk, beserta ada tidaknya kunci bila kesulitannya mengizinkan.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ZoneLabel : MonoBehaviour
    {
        public TMP_Text nameText, detailText;
        public PhoneController phone;
        public float seconds = 4.5f;
        public Color plain = new Color(0.9f, 0.87f, 0.81f, 0.7f);
        public Color found = new Color(0.95f, 0.76f, 0.38f);

        CanvasGroup group;
        RoomScout scout;
        RoomType shown;
        float until;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
        }

        void Start()
        {
            scout = RoomScout.Instance;
            scout.Entered += Show;
        }

        void OnDestroy()
        {
            if (scout != null) scout.Entered -= Show;
        }

        void Show(RoomType type)
        {
            shown = type;
            until = Time.time + seconds;
            nameText.text = RoomScout.NameOf(type);
        }

        void Update()
        {
            if (Time.time < until)
            {
                var status = scout.Status(shown);
                detailText.text = RoomScout.Hint(shown, status);
                detailText.color = status == RoomStatus.HasKey ? found : plain;
            }
            // HP menampilkan keterangan yang sama di tempat yang sama.
            bool visible = Time.time < until && (phone == null || !phone.Visible);
            group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, Time.deltaTime * (visible ? 4f : 2.5f));
        }
    }
}
