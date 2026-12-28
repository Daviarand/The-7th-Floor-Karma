using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Ibu yang duduk membelakangi pemain: bernapas, terisak, dan menoleh.</summary>
    public class MotherPose : MonoBehaviour
    {
        public Transform chest, neck, head;
        [Range(0, 1), Tooltip("Seberapa kuat bahunya berguncang karena menangis")] public float weeping;
        [Range(0, 1), Tooltip("0 menunduk ke depan, 1 menoleh penuh ke belakang")] public float turn;
        [Tooltip("Menoleh ke sisi mana, dan sejauh apa (derajat)")] public float turnAngle = 78f;

        Quaternion chestRest, neckRest, headRest;
        float sob;

        void Awake()
        {
            chestRest = chest.localRotation;
            neckRest = neck.localRotation;
            headRest = head.localRotation;
        }

        void LateUpdate()
        {
            float t = Time.time;
            float breath = Mathf.Sin(t * 1.7f) * 0.7f;
            // Isakan datang beruntun lalu reda, bukan getaran yang terus-menerus.
            float wave = Mathf.Max(0f, Mathf.PerlinNoise(t * 0.55f, 4.2f) - 0.35f) * 1.6f;
            sob = Mathf.Lerp(sob, wave * weeping, Time.deltaTime * 4f);
            float shake = sob * (Mathf.Sin(t * 14f) * 0.8f + Mathf.Sin(t * 9.1f) * 0.5f);

            chest.localRotation = chestRest;
            neck.localRotation = neckRest;
            head.localRotation = headRest;
            Vector3 right = transform.right, up = transform.up;
            chest.rotation = Quaternion.AngleAxis(breath + shake, right) * chest.rotation;
            neck.rotation = Quaternion.AngleAxis(turn * turnAngle * 0.3f, up) * Quaternion.AngleAxis(-turn * 9f, right) * neck.rotation;
            head.rotation = Quaternion.AngleAxis(turn * turnAngle * 0.7f, up) * Quaternion.AngleAxis(shake * 0.8f - turn * 14f, right) * head.rotation;
        }
    }
}
