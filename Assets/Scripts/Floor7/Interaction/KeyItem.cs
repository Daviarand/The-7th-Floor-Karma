using UnityEngine;

namespace SeventhFloor
{
    public class KeyItem : MonoBehaviour, IInteractable
    {
        public Transform model;
        public float spinSpeed = 40f;
        [Header("Di dalam perabot")]
        public float storedScale = 0.55f;
        public Vector3 storedOffset = new Vector3(0, 0.02f, 0), storedTilt = new Vector3(90, 25, 0);

        bool taken;

        /// <summary>Tergeletak diam di dalam perabot, tidak melayang berputar.</summary>
        public bool Stored { get; private set; }

        /// <summary>Merebahkan kunci dengan ukuran yang muat di laci.</summary>
        public void Settle()
        {
            Stored = true;
            model.localScale *= storedScale;
            model.localPosition = storedOffset;
            model.localRotation = Quaternion.Euler(storedTilt) * model.localRotation;
        }

        /// <summary>Ruangan tempat kunci ini diletakkan.</summary>
        public RoomType Room { get; set; }

        public string Prompt => "E - Ambil kunci";
        public bool CanInteract => !taken;

        void Update()
        {
            if (model != null && !Stored) model.Rotate(0, spinSpeed * Time.deltaTime, 0, Space.World);
        }

        public void Interact()
        {
            if (taken) return;
            taken = true;
            gameObject.SetActive(false);
            Destroy(gameObject);
            RunSession.Current.TakeKey();
        }
    }
}
