using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SeventhFloor
{
    /// <summary>
    /// Pengukur kelancaran. Hanya hidup bila game dijalankan dengan <c>-floor7fps hasil.txt</c>:
    /// berkeliling lantai di tahap awal dan akhir, menulis hasilnya, lalu keluar.
    /// </summary>
    public class FpsProbe : MonoBehaviour
    {
        const int Spots = 12;
        const float SecondsPerSpot = 1.2f;

        string output;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-floor7fps");
            if (at < 0 || at + 1 >= args.Length) return;
            var go = new GameObject("Pengukur FPS");
            DontDestroyOnLoad(go);
            go.AddComponent<FpsProbe>().output = args[at + 1];
        }

        IEnumerator Start()
        {
            AudioListener.volume = 0f;
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            RunSession.NewGame(3);
            yield return SceneManager.LoadSceneAsync("MainScene");
            yield return new WaitForSeconds(9f);

            var lines = new List<string> { $"{SystemInfo.graphicsDeviceName}, {Screen.width}x{Screen.height}, {QualitySettings.names[QualitySettings.GetQualityLevel()]}" };
            var player = GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerMovement>();
            player.Frozen = true;
            var floor = FloorBuilder.Instance;
            foreach (int stage in new[] { 0, 2, 3 })
            {
                CurseDirector.Instance.SetStage(stage, instant: true);
                var frames = new List<float>();
                for (int i = 0; i < Spots; i++)
                {
                    player.Teleport(floor.PatrolPoint(player.transform.position) + Vector3.up, Quaternion.Euler(0, i * 97f, 0));
                    if (Flashlight.Instance.IsOn != (i % 2 == 0)) Flashlight.Instance.Toggle();
                    // Bingkai pertama setelah berpindah tempat tidak mewakili permainan biasa.
                    yield return new WaitForSeconds(0.35f);
                    for (float t = 0; t < SecondsPerSpot; t += Time.unscaledDeltaTime)
                    {
                        player.transform.Rotate(0, 60f * Time.unscaledDeltaTime, 0);
                        yield return null;
                        frames.Add(Time.unscaledDeltaTime);
                    }
                }
                var slow = frames.OrderByDescending(f => f).Take(Mathf.Max(1, frames.Count / 100)).Average();
                lines.Add($"tahap {stage}: rata-rata {frames.Count / frames.Sum():F0} FPS, 1% terendah {1f / slow:F0} FPS, terlama {frames.Max() * 1000f:F0} ms");
            }
            File.WriteAllLines(output, lines);
            Application.Quit();
        }
    }
}
