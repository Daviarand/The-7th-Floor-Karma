using System.Collections.Generic;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Mematikan lampu yang jauh dari pemain agar permainan tetap lancar.</summary>
    public class LightDistanceCuller : MonoBehaviour
    {
        public float maxDistance = 18f;
        public float interval = 0.25f;

        readonly List<Light> lights = new List<Light>();
        Transform viewer;
        float nextCheck;

        public void SetLights(IEnumerable<Light> newLights)
        {
            lights.Clear();
            lights.AddRange(newLights);
            nextCheck = 0f;
        }

        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + interval;
            if (viewer == null)
            {
                var player = GameObject.FindGameObjectWithTag("Player");
                if (player == null) return;
                viewer = player.transform;
            }
            float limit = maxDistance * maxDistance;
            foreach (var l in lights)
                if (l != null) l.enabled = (l.transform.position - viewer.position).sqrMagnitude < limit;
        }
    }
}
