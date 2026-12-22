using UnityEngine;

namespace SeventhFloor
{
    public class KeyItem : MonoBehaviour, IInteractable
    {
        public Transform model;
        public float spinSpeed = 40f;

        bool taken;

        public string Prompt => "E - Ambil kunci";
        public bool CanInteract => !taken;

        void Update()
        {
            if (model != null) model.Rotate(0, spinSpeed * Time.deltaTime, 0, Space.World);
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
