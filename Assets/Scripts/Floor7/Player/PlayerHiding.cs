using System.Collections;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Pemain di dalam loker: tidak bisa bergerak, hanya mengintip lewat celah pintu.</summary>
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerHiding : MonoBehaviour
    {
        public static PlayerHiding Instance { get; private set; }

        public float maxYaw = 35f, maxPitch = 14f;
        public float enterSeconds = 0.6f;

        PlayerMovement movement;
        CharacterController body;
        Transform view;
        Coroutine entering;
        float yaw, pitch;
        bool explained;

        public Locker Current { get; private set; }
        public bool IsHidden => Current != null;

        void Awake()
        {
            Instance = this;
            movement = GetComponent<PlayerMovement>();
            body = GetComponent<CharacterController>();
            view = GetComponentInChildren<Camera>().transform;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Enter(Locker locker)
        {
            if (IsHidden || locker.Broken || RunSession.Current.IsOver) return;
            Current = locker;
            movement.Hidden = true;
            body.enabled = false;
            // Badannya diturunkan sebanyak kamera naik, supaya pandangan tidak meloncat.
            transform.position += Vector3.down * movement.StandUp();
            yaw = pitch = 0f;
            locker.MarkUsed();
            entering = StartCoroutine(MoveInside(locker));
            if (explained) return;
            explained = true;
            NotificationUI.Instance.ShowNow("Dari dalam sini, tatapanmu tidak membekukannya", 4f);
        }

        IEnumerator MoveInside(Locker locker)
        {
            var startPosition = transform.position;
            var startRotation = transform.rotation;
            var startView = view.localRotation;
            var inside = locker.eye.position - locker.eye.rotation * view.localPosition;
            for (float t = 0; t < 1f; t += Time.deltaTime / enterSeconds)
            {
                locker.SetDoor(Mathf.Clamp01(Mathf.Min(t * 4f, (1f - t) * 4f)));
                float k = Mathf.SmoothStep(0, 1, (t - 0.15f) / 0.6f);
                transform.SetPositionAndRotation(Vector3.Lerp(startPosition, inside, k), Quaternion.Slerp(startRotation, locker.eye.rotation, k));
                view.localRotation = Quaternion.Slerp(startView, Quaternion.identity, k);
                yield return null;
            }
            locker.SetDoor(0f);
            transform.SetPositionAndRotation(inside, locker.eye.rotation);
            view.localRotation = Quaternion.identity;
            entering = null;
        }

        void Update()
        {
            if (!IsHidden || entering != null || movement.Frozen || Time.timeScale == 0f) return;
            yaw = Mathf.Clamp(yaw + Input.GetAxis("Mouse X") * movement.mouseSensitivity * GameSettings.Mouse, -maxYaw, maxYaw);
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * movement.mouseSensitivity * GameSettings.Mouse, -maxPitch, maxPitch);
            view.localRotation = Quaternion.Euler(pitch, yaw, 0);
        }

        public void Leave()
        {
            if (!IsHidden) return;
            var locker = Current;
            Current = null;
            if (entering != null) StopCoroutine(entering);
            entering = null;
            locker.SetDoor(0f);
            movement.Teleport(locker.exit.position, locker.exit.rotation);
            movement.Hidden = false;
            locker.MarkLeft();
        }

        /// <returns>false jika pemain sudah lebih dulu keluar.</returns>
        public bool PullOut()
        {
            if (!IsHidden) return false;
            Current.PlayBreak();
            Leave();
            return true;
        }
    }
}
