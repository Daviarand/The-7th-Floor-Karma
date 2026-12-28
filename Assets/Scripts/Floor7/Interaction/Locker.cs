using System.Collections.Generic;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Loker atau lemari tempat bersembunyi. Sumbu Z mengarah ke depan pintunya.</summary>
    public class Locker : MonoBehaviour, IInteractable
    {
        public static readonly List<Locker> All = new List<Locker>();

        public Transform hinge;
        public Transform eye;
        public Transform exit;
        [Tooltip("Goresan yang muncul saat loker sudah tidak aman")] public GameObject scratches;
        public AudioSource audioSource;
        public AudioClip doorClip;
        public AudioClip breakClip;
        public float openAngle = -110f;

        RunState run;

        /// <summary>Berapa kali loker ini dipakai pada putaran ini.</summary>
        public int Uses { get; private set; }
        public bool Broken { get; private set; }
        public bool Worn => Uses >= LockerRules.SafeUses;

        static PlayerHiding Hiding => PlayerHiding.Instance;
        bool PlayerInside => Hiding != null && Hiding.Current == this;

        public bool CanInteract => Hiding != null;
        public string Prompt => PlayerInside ? "E - Keluar"
            : Broken ? "Pintunya hancur"
            : Worn ? "E - Sembunyi (pintunya sudah rusak)" : "E - Sembunyi";

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Start()
        {
            run = RunSession.Current;
            run.LiftOpened += Break;
            scratches.SetActive(false);
        }

        void OnDestroy()
        {
            if (run != null) run.LiftOpened -= Break;
        }

        public void Interact()
        {
            if (PlayerInside) Hiding.Leave();
            else if (Broken) NotificationUI.Instance.ShowNow("Tidak ada lagi tempat bersembunyi");
            else Hiding.Enter(this);
        }

        public void MarkUsed()
        {
            Uses++;
            if (audioSource != null && doorClip != null) audioSource.PlayOneShot(doorClip);
        }

        /// <summary>Dipanggil setelah pemain keluar, supaya goresannya terlihat olehnya.</summary>
        public void MarkLeft()
        {
            if (audioSource != null && doorClip != null) audioSource.PlayOneShot(doorClip);
            if (!Worn || Broken || scratches.activeSelf) return;
            scratches.SetActive(true);
            NotificationUI.Instance.Show("Loker ini tidak akan menahannya lagi");
        }

        /// <param name="open">0 tertutup, 1 terbuka penuh.</param>
        public void SetDoor(float open)
        {
            if (!Broken) hinge.localRotation = Quaternion.Euler(0, openAngle * open, 0);
        }

        /// <summary>Angel mengamuk: semua loker rusak dan terbuka.</summary>
        void Break()
        {
            if (PlayerInside) Hiding.Leave();
            Broken = true;
            scratches.SetActive(true);
            hinge.localRotation = Quaternion.Euler(0, openAngle * Random.Range(0.7f, 1.1f), Random.Range(4f, 9f));
            PlayBreak();
        }

        public void PlayBreak()
        {
            if (audioSource != null && breakClip != null) audioSource.PlayOneShot(breakClip);
        }
    }
}
