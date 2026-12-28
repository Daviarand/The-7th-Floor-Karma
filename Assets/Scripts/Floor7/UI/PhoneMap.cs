using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SeventhFloor
{
    /// <summary>
    /// Isi layar HP di atas gambar peta: nama ruangan yang pernah dimasuki, lift, arah utara, sinyal, dan kunci.
    /// Letak kunci dan Angel tidak pernah ditampilkan, kecuali di mode developer.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class PhoneMap : MonoBehaviour
    {
        public MinimapCamera map;
        [Tooltip("Tanda contoh; disalin untuk tiap ruangan")] public MapBlip blipTemplate;
        [Tooltip("Area peta yang tidak tertutup bilah atas dan bawah")] public RectTransform area;
        public RectTransform north;
        public Sprite liftIcon, keyIcon;

        [Header("Keterangan")]
        public TMP_Text placeText;
        public TMP_Text detailText, warningText;
        public Image[] keySlots;
        public Image[] signalBars;
        [Tooltip("Menutup seluruh layar saat HP mati")] public CanvasGroup dead;

        [Header("Warna")]
        public Color bright = new Color(0.94f, 0.95f, 0.97f);
        public Color dim = new Color(0.94f, 0.95f, 0.97f, 0.5f);
        public Color gold = new Color(1f, 0.78f, 0.3f);
        public Color lift = new Color(0.45f, 0.78f, 1f);
        public Color alarm = new Color(1f, 0.28f, 0.22f);

        readonly List<(MapBlip blip, RoomPlacement room, Vector3 position)> blips = new List<(MapBlip, RoomPlacement, Vector3)>();
        readonly List<MapBlip> secrets = new List<MapBlip>();
        FloorLayout built;
        Camera view;

        void LateUpdate()
        {
            var floor = FloorBuilder.Instance;
            if (map.phone != null && !map.phone.Visible || floor == null || !floor.IsReady || RoomScout.Instance == null) return;
            if (view == null) view = map.GetComponent<Camera>();
            if (built != floor.Layout) MakeBlips(floor);

            foreach (var (blip, room, position) in blips) Place(blip, room, position);
            PlaceSecrets(floor);
            north.localRotation = Quaternion.Euler(0, 0, view.transform.eulerAngles.y);
            ShowPlace();
            ShowSignal();
            dead.alpha = map.phone != null && map.phone.Dying ? (Random.value < 0.35f ? 0.25f : 1f) : 0f;
        }

        void MakeBlips(FloorBuilder floor)
        {
            built = floor.Layout;
            foreach (var b in blips) Destroy(b.blip.gameObject);
            blips.Clear();
            foreach (var room in built.Rooms)
            {
                var blip = Instantiate(blipTemplate, area);
                bool isLift = room.Type == RoomType.Lobi;
                blip.Show(isLift ? liftIcon : null, "", isLift ? "LIFT" : RoomScout.NameOf(room.Type), isLift ? lift : bright, isLift ? lift : bright);
                blips.Add((blip, room, floor.transform.TransformPoint(built.AreaCenter(room.Area))));
            }
        }

        void Place(MapBlip blip, RoomPlacement room, Vector3 world)
        {
            float level = 0f;
            if (MapFog.Instance != null) foreach (var cell in room.Area.allPositionsWithin) level = Mathf.Max(level, MapFog.Instance.Level(cell));
            bool known = room.Type == RoomType.Lobi || MapFog.RevealAll || RunSession.KnownRooms.Contains(room.Type);
            // Nama ruangan yang sedang dimasuki sudah ada di kartu bawah, dan di peta akan tertutup panah pemain.
            bool here = RoomScout.Instance.Current == room.Type;
            if (!Put(blip, world, known && level > 0.02f && !here, room)) return;
            blip.SetAlpha(Mathf.Lerp(0.35f, 1f, level));
        }

        /// <summary>
        /// Menaruh tanda di letaknya; yang di luar layar disembunyikan. Nama ruangan besar digeser
        /// ke bagian yang masih terlihat, selama tetap di dalam ruangannya.
        /// </summary>
        bool Put(MapBlip blip, Vector3 world, bool show, RoomPlacement? room = null)
        {
            var canvas = (RectTransform)area.parent;
            var p = view.WorldToViewportPoint(world);
            var at = new Vector2((p.x - 0.5f) * canvas.rect.width, (p.y - 0.5f) * canvas.rect.height) - (Vector2)area.localPosition;
            var half = area.rect.size * 0.5f - Vector2.one * 40f;
            var inside = new Vector2(Mathf.Clamp(at.x, -half.x, half.x), Mathf.Clamp(at.y, -half.y, half.y));
            if (inside != at)
            {
                var full = inside + (Vector2)area.localPosition;
                var ground = view.ViewportToWorldPoint(new Vector3(full.x / canvas.rect.width + 0.5f, full.y / canvas.rect.height + 0.5f, p.z));
                show &= room != null && room.Value.Area.Contains(FloorLayout.CellAt(FloorBuilder.Instance.transform.InverseTransformPoint(ground)));
                at = inside;
            }
            blip.gameObject.SetActive(show);
            if (show) blip.transform.localPosition = at;
            return show;
        }

        // Kunci dan Angel, hanya saat seluruh peta dibuka dari mode developer.
        void PlaceSecrets(FloorBuilder floor)
        {
            int used = 0;
            MapBlip Next()
            {
                if (used == secrets.Count) secrets.Add(Instantiate(blipTemplate, area));
                return secrets[used++];
            }
            if (MapFog.RevealAll)
            {
                foreach (var key in floor.KeysLeft)
                {
                    var blip = Next();
                    blip.Show(keyIcon, "", "", gold, gold);
                    Put(blip, key.transform.position, true);
                }
                if (AngelAI.Instance != null)
                {
                    var blip = Next();
                    blip.Show(null, "A", "", alarm, alarm);
                    Put(blip, AngelAI.Instance.transform.position, true);
                }
            }
            for (int i = used; i < secrets.Count; i++) secrets[i].gameObject.SetActive(false);
        }

        void ShowPlace()
        {
            var scout = RoomScout.Instance;
            placeText.text = scout.Current == null ? "Lorong Lantai 7" : RoomScout.NameOf(scout.Current.Value);
            string hint = scout.Current == null ? "" : RoomScout.Hint(scout.Current.Value, scout.Status(scout.Current.Value));
            detailText.text = hint;
            detailText.color = scout.Current != null && scout.Status(scout.Current.Value) == RoomStatus.HasKey ? gold : dim;
            for (int i = 0; i < keySlots.Length; i++) keySlots[i].color = i < RunSession.Current.Keys ? gold : new Color(1, 1, 1, 0.16f);
        }

        void ShowSignal()
        {
            // Tidak pernah ada layanan di lantai ini; batangnya hanya berkedut saat ia mendekat.
            for (int i = 0; i < signalBars.Length; i++)
                signalBars[i].color = map.Interference > 0.05f && Random.value < map.Interference * 0.6f ? alarm : new Color(1, 1, 1, 0.2f);
            warningText.enabled = map.Interference > 0.15f && Mathf.Repeat(Time.time, 0.7f) < 0.5f;
        }
    }
}
