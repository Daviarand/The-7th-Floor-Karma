using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>
    /// Satu bagian perabot yang dibuka sendiri: satu laci, sepasang pintu, atau satu tutup. Isinya baru terlihat
    /// dan bisa diambil setelah terbuka. Yang sudah dibuka tetap terbuka sampai pemain menutupnya.
    /// </summary>
    public class Searchable : MonoBehaviour, IInteractable
    {
        [Serializable]
        public struct Part
        {
            [Tooltip("Titik engsel, sejajar dengan perabotnya")] public Transform hinge;
            [Tooltip("Pergeseran saat terbuka penuh")] public Vector3 slide;
            [Tooltip("Putaran saat terbuka penuh")] public Vector3 turn;
        }

        [Serializable]
        public struct Slot
        {
            [Tooltip("Tepat di permukaan alasnya")] public Transform point;
            [Tooltip("Separuh lebar dan kedalaman bidang yang datar, dalam meter")] public Vector2 space;
        }

        public static readonly List<Searchable> All = new List<Searchable>();

        /// <summary>Isi baru bisa diambil setelah terbuka sejauh ini.</summary>
        const float Reachable = 0.55f;

        public string label = "lemari";
        public Part[] parts;
        [Tooltip("Tempat isinya diletakkan")] public Slot[] slots;
        [Tooltip("Perabot tempat bagian ini berada; laci-laci satu bufet punya badan yang sama")] public Transform body;
        [Tooltip("Daerah yang ditatap pemain")] public BoxCollider gaze;
        [Tooltip("Barang remeh di dalamnya, hanya digambar selama terbuka")] public GameObject[] clutter = { };
        public float seconds = 0.9f;
        [Tooltip("Jarak terdengarnya oleh Angel")] public float noise = Noise.Search;
        public AudioSource audioSource;
        public AudioClip openClip, closeClip;
        [Tooltip("Sumbu Z-nya menunjuk ke arah bukaan")] public Transform front;
        [Tooltip("Pintu dan laci hanya bisa dibuka dari depan, tutup peti dari mana saja")] public bool frontOnly;
        [Tooltip("Kotak padat seluruh perabotnya")] public Collider solid;
        [Tooltip("Boleh kosong; menyala selama terbuka, misalnya di kulkas")] public Light inner;

        readonly List<(GameObject thing, IInteractable item)> loot = new List<(GameObject, IInteractable)>();
        Vector3[] shutPositions;
        Quaternion[] shutRotations;
        float opened, innerPower;
        Coroutine motion;

        /// <summary>null berarti berada di lorong.</summary>
        public RoomType? Room { get; set; }
        public bool IsOpen { get; private set; }
        /// <summary>Pernah dibuka pada percobaan ini.</summary>
        public bool Checked { get; private set; }
        public bool Moving => motion != null;
        public bool HasLoot => Next() != null;
        /// <summary>Banyaknya benda yang diletakkan di sini, termasuk yang sudah diambil.</summary>
        public int Stored => loot.Count;

        public bool CanInteract => true;

        /// <summary>Titik yang ditatap untuk membukanya: muka laci atau pintunya, atau tengah petinya.</summary>
        public Vector3 Aim => gaze.transform.TransformPoint(gaze.center + (frontOnly ? Vector3.forward * (gaze.size.z * 0.5f - 0.01f) : Vector3.zero));

        public bool InFront(Vector3 eye) => !frontOnly || Vector3.Dot(eye - front.position, front.forward) > 0f;

        /// <summary>Dari belakang, pintu dan lacinya tidak terlihat. Laci yang sudah ditarik terlihat dari mana saja.</summary>
        public bool CanOpenFrom(Vector3 eye) => IsOpen || InFront(eye);

        /// <summary>Apakah kotak padat ini milik perabot yang terbuka dan masih ada isinya.</summary>
        public static bool ShowsLoot(Collider solid)
        {
            foreach (var s in All) if (s.solid == solid && s.IsOpen && s.HasLoot) return true;
            return false;
        }

        public string Prompt
        {
            get
            {
                if (!IsOpen) return Checked ? $"E - Buka {label} (sudah diperiksa)" : $"E - Buka {label}";
                if (opened < Reachable) return "";
                var item = Next();
                if (item != null) return item.Prompt;
                return LeftBattery() ? "E - Tutup (baterai senter masih penuh)" : $"E - Tutup {label}";
            }
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Prepare()
        {
            if (shutPositions != null) return;
            shutPositions = Array.ConvertAll(parts, p => p.hinge.localPosition);
            shutRotations = Array.ConvertAll(parts, p => p.hinge.localRotation);
            if (inner != null) innerPower = inner.intensity;
            Pose(0f);
        }

        void Awake() => Prepare();

        /// <summary>
        /// Meletakkan benda di alasnya, dengan letak dan arah acak. Benda itu tidak terlihat sampai tempatnya dibuka.
        /// Titik asal benda harus di sisi bawahnya, dengan sisi panjang di sumbu X.
        /// </summary>
        public void Put(GameObject item, System.Random rng)
        {
            // Rak yang masih kosong didahulukan, supaya isinya tidak bertumpuk.
            int least = slots.Min(s => Resting(s));
            var free = slots.Where(s => Resting(s) == least).ToArray();
            var slot = free[rng.Next(free.Length)];
            if (item.TryGetComponent<CoinItem>(out var coin)) coin.Stored = true;
            foreach (var c in item.GetComponentsInChildren<Collider>()) c.enabled = false;
            item.transform.rotation = Quaternion.identity;
            var size = item.GetComponentInChildren<MeshRenderer>().bounds;
            foreach (var r in item.GetComponentsInChildren<MeshRenderer>()) size.Encapsulate(r.bounds);
            float reach = new Vector2(size.extents.x, size.extents.z).magnitude;
            float Spread() => (float)rng.NextDouble() * 2f - 1f;
            // Di tempat sempit, benda panjang diletakkan melintang supaya tidak menembus dinding laci.
            bool roomy = reach <= Mathf.Min(slot.space.x, slot.space.y);
            float yaw = roomy ? Spread() * 180f : Spread() * 12f;
            float side = Mathf.Max(0f, slot.space.x - (roomy ? reach : size.extents.x)), depth = Mathf.Max(0f, slot.space.y - (roomy ? reach : size.extents.z));
            var at = slot.point;
            item.transform.SetPositionAndRotation(at.position + at.right * (Spread() * side) + at.forward * (Spread() * depth), at.rotation * Quaternion.Euler(0, yaw, 0));
            // Mengikuti laci yang ditarik, tanpa ikut mengecil bersama perabotnya.
            item.transform.SetParent(at, true);
            loot.Add((item, item.GetComponent<IInteractable>()));
            item.SetActive(false);
        }

        static int Resting(Slot s) => s.point.childCount;

        IInteractable Next()
        {
            foreach (var (thing, item) in loot)
                if (thing != null && item.CanInteract && !(item is BatteryItem && BatteryItem.Full)) return item;
            return null;
        }

        bool LeftBattery()
        {
            foreach (var (thing, item) in loot) if (thing != null && item is BatteryItem && item.CanInteract) return true;
            return false;
        }

        public void Interact()
        {
            // Tombol yang ditekan berulang saat pintunya masih bergerak diabaikan.
            if (Moving) return;
            if (IsOpen)
            {
                var item = Next();
                if (item != null) { item.Interact(); return; }
            }
            Toggle();
        }

        public void Toggle()
        {
            if (Moving) return;
            Prepare();
            IsOpen = !IsOpen;
            Checked = true;
            if (IsOpen)
            {
                Noise.Emit(Aim, noise);
                ShowContents(true);
            }
            var clip = IsOpen ? openClip : closeClip;
            if (audioSource != null && clip != null)
            {
                // Laci yang dibuka berurutan tidak terdengar persis sama.
                audioSource.pitch = UnityEngine.Random.Range(0.92f, 1.08f);
                audioSource.PlayOneShot(clip);
            }
            motion = StartCoroutine(Move(IsOpen ? 1f : 0f));
        }

        IEnumerator Move(float target)
        {
            while (!Mathf.Approximately(opened, target))
            {
                opened = Mathf.MoveTowards(opened, target, Time.deltaTime / seconds);
                Pose(opened);
                yield return null;
            }
            if (target <= 0f) ShowContents(false);
            motion = null;
        }

        void ShowContents(bool on)
        {
            foreach (var (item, _) in loot) if (item != null) item.SetActive(on);
            foreach (var c in clutter) c.SetActive(on);
        }

        void Pose(float amount)
        {
            float ease = Mathf.SmoothStep(0f, 1f, amount);
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i].hinge.localPosition = shutPositions[i] + parts[i].slide * ease;
                parts[i].hinge.localRotation = shutRotations[i] * Quaternion.Euler(parts[i].turn * ease);
            }
            if (inner == null) return;
            inner.intensity = innerPower * ease;
            inner.enabled = amount > 0f;
        }
    }
}
