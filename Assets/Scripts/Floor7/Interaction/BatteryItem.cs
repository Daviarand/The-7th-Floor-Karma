using UnityEngine;

namespace SeventhFloor
{
    public class BatteryItem : MonoBehaviour, IInteractable
    {
        public float amount = 0.5f;
        public AudioClip pickupClip;

        bool taken;

        /// <summary>Senter belum membutuhkan baterai.</summary>
        public static bool Full => Flashlight.Instance == null || Flashlight.Instance.Battery.Charge > 0.98f;

        public bool CanInteract => !taken;
        public string Prompt => Full ? "Baterai senter masih penuh" : "E - Ambil baterai";

        public void Interact()
        {
            if (taken || Full) return;
            taken = true;
            Flashlight.Instance.AddBattery(amount);
            if (pickupClip != null) AudioSource.PlayClipAtPoint(pickupClip, transform.position);
            NotificationUI.Instance.ShowNow($"Baterai senter: {Mathf.CeilToInt(Flashlight.Instance.Battery.Charge * 100f)}%", 2f);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
