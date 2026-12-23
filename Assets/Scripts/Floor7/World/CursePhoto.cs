using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Foto ibu yang rusak sedikit demi sedikit.</summary>
    public class CursePhoto : MonoBehaviour
    {
        public Renderer picture;
        [Tooltip("Satu material untuk tiap tahap 0-3")] public Material[] stages;

        public void Apply(int stage) => picture.sharedMaterial = stages[Mathf.Clamp(stage, 0, stages.Length - 1)];
    }
}
