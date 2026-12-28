using System;
using System.Collections;
using UnityEngine;

namespace SeventhFloor
{
    /// <summary>
    /// Adegan singkat saat pemain tertangkap tetapi belum mati: kamera dipalingkan ke Angel,
    /// lalu layar gelap sekejap selagi ia menjauh. Tanpa ini pemain kehilangan nyawa tanpa tahu sebabnya.
    /// </summary>
    [RequireComponent(typeof(Camera), typeof(Jumpscare))]
    public class AngelGrab : MonoBehaviour
    {
        public float turnSeconds = 0.22f;
        public float holdSeconds = 0.85f;
        public float darkSeconds = 0.3f;
        public float returnSeconds = 0.45f;
        [Tooltip("Jaraknya dari pemain; terlalu dekat membuat kamera masuk ke tubuhnya")] public float distance = 1.05f;

        Light glow;

        public bool Playing { get; private set; }

        /// <param name="whileDark">Dipanggil saat layar gelap, untuk memindahkan Angel.</param>
        public IEnumerator Play(AngelAI angel, PlayerMovement player, CanvasGroup black, Action whileDark)
        {
            Playing = true;
            angel.Pose(player.transform.position, distance);

            glow = new GameObject("Cahaya Tangkapan").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = new Vector3(0.25f, -0.35f, 0.1f);
            glow.range = 3.5f;
            glow.intensity = 1.6f;
            glow.color = new Color(1f, 0.86f, 0.74f);

            // Letak kepala dalam pose menyerang sudah diukur untuk adegan kematian.
            var head = GetComponent<Jumpscare>().attackHead;
            var from = transform.rotation;
            for (float t = 0; t < turnSeconds + holdSeconds; t += Time.deltaTime)
            {
                var to = Quaternion.LookRotation(angel.transform.position + angel.transform.rotation * head - transform.position);
                player.Look(Quaternion.Slerp(from, to, Mathf.SmoothStep(0, 1, t / turnSeconds)));
                yield return null;
            }
            black.alpha = 1f;
            Destroy(glow.gameObject);
            whileDark();
            yield return new WaitForSeconds(darkSeconds);
            Playing = false;
            for (float t = 0; t < returnSeconds; t += Time.deltaTime)
            {
                black.alpha = 1f - t / returnSeconds;
                yield return null;
            }
            black.alpha = 0f;
        }

        /// <summary>Dipakai saat nyawa terakhir habis di tengah adegan.</summary>
        public void Abort(CanvasGroup black)
        {
            Playing = false;
            black.alpha = 0f;
            if (glow != null) Destroy(glow.gameObject);
        }
    }
}
