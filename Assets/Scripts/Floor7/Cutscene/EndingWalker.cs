using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Berjalan pelan di kamar pada adegan terakhir. Tidak ada lari, senter, atau Angel di sini.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class EndingWalker : MonoBehaviour
    {
        public Transform view;
        public float speed = 1.25f;
        public float mouseSensitivity = 2f;
        public AudioSource footsteps;

        CharacterController body;
        float pitch, stride, eyeHeight;

        /// <summary>Jarak yang sudah ditempuh, supaya petunjuk hanya tampil bagi yang diam saja.</summary>
        public float Walked { get; private set; }

        void Awake()
        {
            body = GetComponent<CharacterController>();
            eyeHeight = view.localPosition.y;
        }

        void OnEnable() => pitch = Mathf.DeltaAngle(0f, view.localEulerAngles.x);

        void OnDisable()
        {
            if (footsteps.isPlaying) footsteps.Stop();
        }

        void Update()
        {
            float look = mouseSensitivity * GameSettings.Mouse;
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * look, -60f, 60f);
            transform.Rotate(Vector3.up * (Input.GetAxis("Mouse X") * look));
            Walk(new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical")), Time.deltaTime);
        }

        public void Walk(Vector2 input, float seconds)
        {
            input = Vector2.ClampMagnitude(input, 1f);
            var before = transform.position;
            body.Move((transform.right * input.x + transform.forward * input.y) * (speed * seconds) + Vector3.down * (3f * seconds));
            var step = transform.position - before;
            step.y = 0f;
            Walked += step.magnitude;
            stride += step.magnitude * Mathf.PI / 0.7f;
            view.localPosition = new Vector3(0, eyeHeight + Mathf.Abs(Mathf.Sin(stride)) * 0.022f, 0);
            view.localRotation = Quaternion.Euler(pitch, 0, 0);
            bool walking = input.sqrMagnitude > 0.01f && step.magnitude > 0.0005f;
            if (walking && !footsteps.isPlaying) footsteps.Play();
            else if (!walking && footsteps.isPlaying) footsteps.Pause();
        }
    }
}
