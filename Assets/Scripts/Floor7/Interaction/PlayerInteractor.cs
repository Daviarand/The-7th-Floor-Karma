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

        IInteractable FindTarget()
        {
            // Di dalam loker, satu-satunya pilihan adalah keluar.
            if (PlayerHiding.Instance != null && PlayerHiding.Instance.IsHidden) return PlayerHiding.Instance.Current;
            int count = Physics.RaycastNonAlloc(view.position, view.forward, hits, range, ~0, QueryTriggerInteraction.Collide);
            Array.Sort(hits, 0, count, HitDistance.Instance);
            for (int i = 0; i < count; i++)
            {
                var c = hits[i].collider;
                if (c.transform.IsChildOf(transform)) continue;
                var item = c.GetComponentInParent<IInteractable>();
                if (item != null && item.CanInteract && !(item is Searchable place && !place.CanOpenFrom(view.position))) return item;
                // Benda padat menutupi yang di belakangnya; area pemicu seperti koin tidak.
                if (!c.isTrigger) return null;
            }
            return null;
        }

        class HitDistance : System.Collections.Generic.IComparer<RaycastHit>
        {
            public static readonly HitDistance Instance = new HitDistance();
            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }
    }
}
