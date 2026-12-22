using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Koin karma, diambil dengan disentuh.</summary>
    public class CoinItem : MonoBehaviour
    {
        public Transform model;
        public float spinSpeed = 90f;

        bool taken;

        void Update()
        {
            if (model != null) model.Rotate(0, spinSpeed * Time.deltaTime, 0, Space.World);
        }

        void OnTriggerEnter(Collider other)
        {
            if (taken || !other.CompareTag("Player")) return;
            taken = true;
            RunSession.Current.TakeCoin();
            Destroy(gameObject);
        }
    }
}
