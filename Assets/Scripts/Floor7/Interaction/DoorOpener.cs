using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Dipasang pada Angel supaya pintu terbuka saat ia lewat.</summary>
    public class DoorOpener : MonoBehaviour
    {
        public float distance = 1.5f;

        void Update()
        {
            foreach (var door in Door.All)
                if (!door.IsOpen && (door.transform.position - transform.position).sqrMagnitude < distance * distance)
                    door.Open(transform.position);
        }
    }
}
