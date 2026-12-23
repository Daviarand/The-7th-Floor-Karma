using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Benda hiasan yang hanya ada pada tahap kutukan tertentu. Tidak boleh punya collider.</summary>
    public class CurseProp : MonoBehaviour
    {
        public int minStage = 1;
        public int maxStage = 3;

        public void Apply(int stage) => gameObject.SetActive(stage >= minStage && stage <= maxStage);
    }
}
