using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SeventhFloor;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>Pengukuran, bukan tes harian: Angel berpatroli 60 detik di 10 denah. Jalankan lewat filter.</summary>
[Explicit]
public class SimulasiPatroli : AngelTestBase
{
    [UnityTest]
    [Timeout(170000)]
    public IEnumerator SepuluhDenah()
    {
        yield return Siapkan();
        // Pemain di luar peta supaya tidak pernah terlihat atau tersentuh.
        interactor.transform.position = new Vector3(500f, 0f, 0f);
        angel.BeginHunt();
        var laporan = new List<string>();
        for (int s = 0; s < 10; s++)
        {
            Builder.Build(s, s);
            yield return null;
            angel.Relocate(Builder.AngelSpawn);
            Time.timeScale = 20f;
            float diam = 0, diamTerlama = 0, jarak = 0;
            int pintu = 0;
            bool membuka = false;
            var sel = new HashSet<Vector2Int>();
            var lama = angel.transform.position;
            var jangkar = lama;
            for (float t = 0; t < 60f; t += Time.deltaTime)
            {
                yield return null;
                var kini = angel.transform.position;
                jarak += Vector3.Distance(kini, lama);
                lama = kini;
                sel.Add(new Vector2Int(Mathf.FloorToInt(kini.x / 4), Mathf.FloorToInt(kini.z / 4)));
                if (angel.OpeningDoor && !membuka) pintu++;
                membuka = angel.OpeningDoor;
                if (membuka || Vector3.Distance(kini, jangkar) > 0.3f) { jangkar = kini; diam = 0; }
                else diam += Time.deltaTime;
                diamTerlama = Mathf.Max(diamTerlama, diam);
            }
            Time.timeScale = 1f;
            laporan.Add($"denah {s}: jarak {jarak:F0} m, {sel.Count} sel, {pintu} pintu, diam terlama {diamTerlama:F1} s");
            Assert.Less(diamTerlama, 5f, string.Join("\n", laporan));
        }
        System.IO.File.WriteAllLines("Library/simulasi-patroli.txt", laporan);
        Assert.AreEqual(3, RunSession.Current.Lives);
    }
}
