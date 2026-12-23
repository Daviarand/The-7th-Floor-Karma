using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SeventhFloor
{
    /// <summary>
    /// Isi layar tablet di atas gambar peta: tanda tiap ruangan, arah utara, sinyal, dan keterangan tempat.
    /// Letak kunci baru muncul setelah pemain masuk ke ruangannya.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class TabletMap : MonoBehaviour
    {
        public MinimapCamera map;
        [Tooltip("Tanda contoh; disalin untuk tiap ruangan")] public MapBlip blipTemplate;
        [Tooltip("Area peta yang tidak tertutup bilah atas dan bawah")] public RectTransform area;
        public RectTransform north;
        public Sprite keyIcon, liftIcon;
        [Tooltip("Lebar sisi kanan bawah yang tertutup jempol")] public float thumbWidth = 90f;

        [Header("Keterangan")]
        public TMP_Text placeText;
        public TMP_Text detailText, checkedText, keysText, warningText;
        public Image[] signalBars;

        [Header("Warna")]
        public Color bright = new Color(0.94f, 0.95f, 0.97f);
        public Color dim = new Color(0.94f, 0.95f, 0.97f, 0.45f);
        public Color gold = new Color(1f, 0.78f, 0.3f);
        public Color lift = new Color(0.45f, 0.78f, 1f);
        public Color alarm = new Color(1f, 0.28f, 0.22f);

        readonly List<(MapBlip blip, RoomType type, Vector3 position)> blips = new List<(MapBlip, RoomType, Vector3)>();
        FloorLayout built;
        Camera view;

        void LateUpdate()
        {
            var floor = FloorBuilder.Instance;
            if (map.phone != null && !map.phone.Visible || floor == null || !floor.IsReady || RoomScout.Instance == null) return;
            if (view == null) view = map.GetComponent<Camera>();
            if (built != floor.Layout) MakeBlips(floor);

            foreach (var (blip, type, position) in blips) Place(blip, type, position);
            north.localRotation = Quaternion.Euler(0, 0, view.transform.eulerAngles.y);
            ShowPlace();
            ShowSignal();
        }

        void MakeBlips(FloorBuilder floor)
        {
            built = floor.Layout;
            foreach (var b in blips) Destroy(b.blip.gameObject);
            blips.Clear();
            foreach (var room in built.Rooms)
            {
                var blip = Instantiate(blipTemplate, area);
                blip.gameObject.SetActive(true);
                blips.Add((blip, room.Type, floor.transform.TransformPoint(built.AreaCenter(room.Area))));
            }
            // Kunci dan lift digambar terakhir supaya tidak tertutup tanda lain.
            blips.Sort((a, b) => (b.type == RoomType.Lobi ? 0 : 1).CompareTo(a.type == RoomType.Lobi ? 0 : 1));
            foreach (var b in blips) b.blip.transform.SetAsLastSibling();
        }

        void Place(MapBlip blip, RoomType type, Vector3 world)
        {
            var status = RoomScout.Instance.Status(type);
            bool isLift = type == RoomType.Lobi, hasKey = !isLift && status == RoomStatus.HasKey;
            if (isLift) blip.Show(liftIcon, "", "LIFT", lift, lift);
            else if (hasKey) blip.Show(keyIcon, "", RoomScout.NameOf(type), gold, gold);
            else if (status == RoomStatus.Unseen) blip.Show(null, "?", RoomScout.NameOf(type), bright, bright);
            else blip.Show(null, "", RoomScout.NameOf(type), dim, dim);

            var canvas = (RectTransform)area.parent;
            // Begitu pemain tahu ada kunci di sana, tandanya menunjuk letak kunci itu sendiri.
            if (hasKey) foreach (var key in FloorBuilder.Instance.KeysLeft) if (key.Room == type) world = key.transform.position;
            var p = view.WorldToViewportPoint(world);
            var at = new Vector2((p.x - 0.5f) * canvas.rect.width, (p.y - 0.5f) * canvas.rect.height) - (Vector2)area.localPosition;
            var half = area.rect.size * 0.5f - Vector2.one * 52f;
            // Jempol menutupi sisi kanan bawah layar.
            float right = at.y < 0f ? half.x - thumbWidth : half.x;
            bool outside = at.x < -half.x || at.x > right || Mathf.Abs(at.y) > half.y;
            // Seperti di GTA, tujuan penting menempel di tepi peta kalau letaknya di luar layar.
            bool pinned = isLift || hasKey;
            blip.gameObject.SetActive(!outside || pinned);
            if (outside) at = new Vector2(Mathf.Clamp(at.x, -half.x, right), Mathf.Clamp(at.y, -half.y, half.y));
            // Nama ruangan yang sedang dimasuki sudah ada di kartu bawah, dan di peta akan tertutup panah pemain.
            blip.SetLabel(!outside && RoomScout.Instance.Current != type);
            blip.transform.localPosition = at;
            blip.transform.localScale = Vector3.one * (hasKey ? 1.1f + 0.12f * Mathf.Sin(Time.time * 5f) : 1f);
        }

        void ShowPlace()
        {
            var scout = RoomScout.Instance;
            if (scout.Current == null)
            {
                placeText.text = "Lorong Lantai 7";
                detailText.text = "Tanda ? belum diperiksa";
                detailText.color = dim;
            }
            else
            {
                var status = scout.Status(scout.Current.Value);
                placeText.text = RoomScout.NameOf(scout.Current.Value);
                detailText.text = RoomScout.Describe(scout.Current.Value, status);
                detailText.color = status == RoomStatus.HasKey && scout.Current != RoomType.Lobi ? gold : dim;
            }
            checkedText.text = $"{scout.Checked}/{scout.Total}";
            keysText.text = $"{RunSession.Current.Keys}/{RunState.KeysNeeded}";
        }

        void ShowSignal()
        {
            int lit = Mathf.CeilToInt((1f - map.Interference) * signalBars.Length);
            for (int i = 0; i < signalBars.Length; i++) signalBars[i].color = i < lit ? bright : new Color(1, 1, 1, 0.2f);
            warningText.enabled = map.Interference > 0.15f && Mathf.Repeat(Time.time, 0.7f) < 0.5f;
        }
    }
}
