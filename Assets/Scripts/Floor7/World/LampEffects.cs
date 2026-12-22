using System.Collections;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>Kedipan lampu sebagai pertanda perubahan di lantai.</summary>
    [RequireComponent(typeof(FloorBuilder))]
    public class LampEffects : MonoBehaviour
    {
        FloorBuilder floor;
        float baseIntensity;
        Coroutine routine;

        void Awake()
        {
            floor = GetComponent<FloorBuilder>();
            baseIntensity = floor.lampPrefab.GetComponentInChildren<Light>().intensity;
        }

        public void Flicker(float seconds)
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Run(seconds));
        }

        IEnumerator Run(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end)
            {
                SetAll(baseIntensity * Random.Range(0.05f, 1.1f));
                yield return new WaitForSeconds(Random.Range(0.05f, 0.15f));
            }
            SetAll(baseIntensity);
            routine = null;
        }

        void SetAll(float intensity)
        {
            foreach (var l in floor.Lamps) if (l != null) l.intensity = intensity;
        }
    }
}
