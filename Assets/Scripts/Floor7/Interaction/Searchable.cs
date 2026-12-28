using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>
    /// Perabot yang bisa dibuka: semua pintu, laci, dan tutupnya bergerak bersama. Isinya baru terlihat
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

        public static readonly List<Searchable> All = new List<Searchable>();

        /// <summary>Isi baru bisa diambil setelah terbuka sejauh ini.</summary>
        const float Reachable = 0.55f;

        public string label = "lemari";
        public Part[] parts;
        [Tooltip("Tempat isinya diletakkan")] public Transform[] slots;
        public float seconds = 0.9f;
        public AudioSource audioSource;
        public AudioClip openClip, closeClip;
        [Tooltip("Sumbu Z-nya menunjuk ke arah bukaan")] public Transform front;
        [Tooltip("Pintu dan laci hanya bisa dibuka dari depan, tutup peti dari mana saja")] public bool frontOnly;
        [Tooltip("Boleh kosong; menyala selama terbuka, misalnya di kulkas")] public Light inner;

        readonly List<(GameObject body, IInteractable item)> loot = new List<(GameObject, IInteractable)>();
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

        /// <summary>Dari belakang, pintu dan lacinya tidak terlihat.</summary>
        public bool CanOpenFrom(Vector3 eye) => !frontOnly || Vector3.Dot(eye - front.position, front.forward) > 0f;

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

        /// <summary>Menyimpan benda di dalam. Benda itu tidak terlihat sampai perabotnya dibuka.</summary>
        public void Put(GameObject body, Transform slot)
        {
            foreach (var c in body.GetComponentsInChildren<Collider>()) c.enabled = false;
            body.transform.SetPositionAndRotation(slot.position, slot.rotation);
            // Mengikuti laci yang ditarik, tanpa ikut mengecil bersama perabotnya.
            body.transform.SetParent(slot, true);
            loot.Add((body, body.GetComponent<IInteractable>()));
            body.SetActive(false);
        }

        IInteractable Next()
        {
            foreach (var (body, item) in loot)
                if (body != null && item.CanInteract && !(item is BatteryItem && BatteryItem.Full)) return item;
            return null;
        }

        bool LeftBattery()
        {
            foreach (var (body, item) in loot) if (body != null && item is BatteryItem && item.CanInteract) return true;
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
                Noise.Emit(transform.position, Noise.Search);
                foreach (var (body, _) in loot) if (body != null) body.SetActive(true);
            }
            var clip = IsOpen ? openClip : closeClip;
            if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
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
            if (target <= 0f) foreach (var (body, _) in loot) if (body != null) body.SetActive(false);
            motion = null;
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
