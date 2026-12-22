using System.Collections;
using System.Linq;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Lift di lobi: jalan keluar yang terbuka setelah tiga kunci terkumpul.</summary>
    public class LiftExit : MonoBehaviour, IInteractable
    {
        public Transform leftDoor;
        public Transform rightDoor;
        public Renderer[] lockLamps;
        public Material lockedMaterial;
        public Material unlockedMaterial;
        public Light cabinLight;
        public float slideDistance = 0.78f;
        public float slideDuration = 1.2f;

        RunState run;

        public int GreenLamps => lockLamps.Count(l => l.sharedMaterial == unlockedMaterial);
        public bool CanInteract => true;
        public string Prompt => run.LiftOpen ? "E - Masuk lift" : LockedText;
        string LockedText => $"Lift terkunci. Kunci: {run.Keys}/{RunState.KeysNeeded}";

        void OnEnable()
        {
            run = RunSession.Current;
            run.KeyTaken += UpdateLamps;
            run.LiftOpened += OpenDoors;
            UpdateLamps(run.Keys);
            cabinLight.enabled = false;
        }

        void OnDisable()
        {
            run.KeyTaken -= UpdateLamps;
            run.LiftOpened -= OpenDoors;
        }

        void UpdateLamps(int keys)
        {
            for (int i = 0; i < lockLamps.Length; i++)
                lockLamps[i].sharedMaterial = i < keys ? unlockedMaterial : lockedMaterial;
        }

        public void Interact()
        {
            if (run.LiftOpen) run.TryFinish();
            else if (NotificationUI.Instance != null) NotificationUI.Instance.Show(LockedText);
        }

        void OpenDoors()
        {
            cabinLight.enabled = true;
            StartCoroutine(Slide());
        }

        IEnumerator Slide()
        {
            Vector3 l = leftDoor.localPosition, r = rightDoor.localPosition;
            for (float t = 0; t < slideDuration; t += Time.deltaTime)
            {
                float d = Mathf.SmoothStep(0, slideDistance, t / slideDuration);
                leftDoor.localPosition = l + Vector3.left * d;
                rightDoor.localPosition = r + Vector3.right * d;
                yield return null;
            }
            leftDoor.localPosition = l + Vector3.left * slideDistance;
            rightDoor.localPosition = r + Vector3.right * slideDistance;
        }
    }
}
