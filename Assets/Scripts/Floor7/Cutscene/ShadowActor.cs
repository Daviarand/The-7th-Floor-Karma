using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Tokoh yang hanya terlihat sebagai bayangan di dinding. Lengannya bisa diangkat untuk menampar.</summary>
    [RequireComponent(typeof(Animator))]
    public class ShadowActor : MonoBehaviour
    {
        [Tooltip("0 mengikuti animasi, 1 tangan terangkat")] public float raise;
        [Tooltip("0 terangkat, 1 terayun ke depan")] public float swing;
        [Tooltip("Tubuh menciut ketakutan")] public float cower;

        Animator body;
        Transform arm, fore, spine;

        void Awake()
        {
            body = GetComponent<Animator>();
            arm = body.GetBoneTransform(HumanBodyBones.RightUpperArm);
            fore = body.GetBoneTransform(HumanBodyBones.RightLowerArm);
            spine = body.GetBoneTransform(HumanBodyBones.Spine);
        }

        void LateUpdate()
        {
            if (cower > 0f) spine.rotation = Quaternion.AngleAxis(-24f * cower, transform.right) * spine.rotation;
            if (raise <= 0f) return;
            Vector3 up = transform.up, forward = transform.forward, right = transform.right;
            // Ke atas-belakang saat ancang-ancang, lalu mendatar ke depan.
            var ready = (up * 0.8f - forward * 0.35f + right * 0.5f).normalized;
            var hit = (forward * 0.95f + up * 0.32f + right * 0.05f).normalized;
            Aim(arm, fore, Vector3.Slerp(ready, hit, swing));
            Aim(fore, body.GetBoneTransform(HumanBodyBones.RightHand), Vector3.Slerp((up - forward * 0.2f).normalized, (forward + up * 0.25f).normalized, swing));
        }

        void Aim(Transform bone, Transform end, Vector3 direction)
        {
            var turn = Quaternion.FromToRotation(end.position - bone.position, direction);
            bone.rotation = Quaternion.Slerp(Quaternion.identity, turn, raise) * bone.rotation;
        }
    }
}
