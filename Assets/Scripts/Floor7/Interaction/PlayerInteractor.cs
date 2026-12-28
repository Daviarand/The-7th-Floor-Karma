using System;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Mencari benda yang ditatap pemain, menampilkan petunjuk, dan menjalankan tombol E.</summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public Transform view;
        public float range = 2.5f;
        public KeyCode key = KeyCode.E;

        readonly RaycastHit[] hits = new RaycastHit[16];

        public IInteractable Target { get; private set; }

        static bool Blocked => Time.timeScale == 0f || RunSession.Current.IsOver;

        void Start()
        {
            if (view == null) view = GetComponentInChildren<Camera>().transform;
        }

        void Update()
        {
            Target = Blocked ? null : FindTarget();
            if (NotificationUI.Instance != null) NotificationUI.Instance.SetPrompt(Target != null ? Target.Prompt : "");
            if (Input.GetKeyDown(key)) TryInteract();
        }

        public bool TryInteract()
        {
            if (Blocked) return false;
            Target = FindTarget();
            if (Target == null) return false;
            Target.Interact();
            return true;
        }

        /// <summary>Benda yang akan dipakai bila tombolnya ditekan sekarang.</summary>
        public IInteractable FindTarget()
        {
            // Di dalam loker, satu-satunya pilihan adalah keluar.
            if (PlayerHiding.Instance != null && PlayerHiding.Instance.IsHidden) return PlayerHiding.Instance.Current;
            int count = Physics.RaycastNonAlloc(view.position, view.forward, hits, range, ~0, QueryTriggerInteraction.Collide);
            Array.Sort(hits, 0, count, HitDistance.Instance);
            IInteractable first = null;
            Collider passed = null;
            float entered = 0f;
            for (int i = 0; i < count; i++)
            {
                var c = hits[i].collider;
                if (c.transform.IsChildOf(transform)) continue;
                var item = c.GetComponentInParent<IInteractable>();
                if (item is Searchable place)
                {
                    // Isi yang sudah terlihat didahulukan daripada pintu atau laci lain yang daerah tatapnya kebetulan terlewati.
                    if (place.IsOpen && place.HasLoot && (passed == null || passed == place.solid && (place.InFront(view.position) || hits[i].distance - entered < 0.35f))) return place;
                    if (!place.CanOpenFrom(view.position)) item = null;
                }
                if (first == null && passed == null && item != null && item.CanInteract) first = item;
                if (c.isTrigger) continue;
                // Benda padat menutupi yang di belakangnya. Kecuali kotak perabotnya sendiri: kotak itu lebih besar
                // daripada bentuk perabotnya, jadi isi laci yang terlihat di tepinya tetap bisa diambil.
                if (passed != null || !Searchable.ShowsLoot(c)) break;
                passed = c;
                entered = hits[i].distance;
            }
            return first;
        }

        class HitDistance : System.Collections.Generic.IComparer<RaycastHit>
        {
            public static readonly HitDistance Instance = new HitDistance();
            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }
    }
}
