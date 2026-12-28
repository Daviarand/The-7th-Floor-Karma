using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Pintu ayun. Daun pintu hanya padat saat tertutup penuh, jadi tidak bisa menjepit pemain.</summary>
    public class Door : MonoBehaviour, IInteractable
    {
        public static readonly List<Door> All = new List<Door>();

        public Transform hinge;
        public Collider[] leafColliders;
        public float openAngle = 95f;
        public float duration = 0.5f;
        public AudioSource audioSource;
        public AudioClip openClip;
        public AudioClip closeClip;
        public AudioClip rattleClip;

        Coroutine motion;

        public bool IsOpen { get; private set; }
        public string Prompt => IsOpen ? "E - Tutup pintu" : "E - Buka pintu";
        public bool CanInteract => true;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public void Interact()
        {
            Noise.Emit(transform.position, Noise.Door);
            if (IsOpen) { Close(); return; }
            var player = GameObject.FindGameObjectWithTag("Player");
            Open(player != null ? player.transform.position : transform.position - transform.forward);
        }

        public void Open() => Open(transform.position - transform.forward);

        /// <summary>Membuka menjauh dari orang yang mendorongnya.</summary>
        public void Open(Vector3 from)
        {
            if (IsOpen) return;
            IsOpen = true;
            float side = Vector3.Dot(from - transform.position, transform.forward) > 0 ? 1f : -1f;
            Move(openAngle * side, openClip);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Move(0f, closeClip);
        }

        /// <summary>Gagang diguncang dari sisi lain: pertanda Angel akan membukanya.</summary>
        public void Rattle()
        {
            if (audioSource != null && rattleClip != null) audioSource.PlayOneShot(rattleClip);
        }

        /// <summary>Apakah garis ini melewati lubang pintu.</summary>
        public bool IsCrossedBy(Vector3 from, Vector3 to)
        {
            var a = transform.InverseTransformPoint(from);
            var b = transform.InverseTransformPoint(to);
            if (a.z * b.z > 0f || Mathf.Approximately(a.z, b.z)) return false;
            return Mathf.Abs(Mathf.Lerp(a.x, b.x, a.z / (a.z - b.z))) < 0.7f;
        }

        void Move(float angle, AudioClip clip)
        {
            if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
            if (motion != null) StopCoroutine(motion);
            motion = StartCoroutine(Swing(Quaternion.Euler(0, angle, 0)));
        }

        IEnumerator Swing(Quaternion target)
        {
            SetSolid(false);
            var start = hinge.localRotation;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                hinge.localRotation = Quaternion.Slerp(start, target, Mathf.SmoothStep(0, 1, t / duration));
                yield return null;
            }
            hinge.localRotation = target;
            if (!IsOpen)
            {
                while (SomeoneInDoorway()) yield return null;
                SetSolid(true);
            }
            motion = null;
        }

        void SetSolid(bool solid)
        {
            foreach (var c in leafColliders) c.isTrigger = !solid;
        }

        bool SomeoneInDoorway()
        {
            var half = new Vector3(0.6f, 0.9f, 0.1f);
            foreach (var c in Physics.OverlapBox(transform.position + Vector3.up, half, transform.rotation, ~0, QueryTriggerInteraction.Ignore))
                if (c is CharacterController || c is CapsuleCollider) return true;
            return false;
        }
    }
}
