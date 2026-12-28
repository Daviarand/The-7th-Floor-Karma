using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SeventhFloor;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>Dua permukaan yang berhimpitan persis akan berkedip saat pemain bergerak.</summary>
public class KedipTests : FloorTestBase
{
    /// <summary>Melihat sasaran dari jarak dekat, lalu menghitung piksel miliknya yang berganti dengan benda lain.</summary>
    static int Berganti(LayarBernomor layar, int nomor, Vector3 mata, Vector3 ke, List<string> lawan)
    {
        // Selebar 0,7 m di sekitar sasaran, sejauh apa pun ia dilihat.
        layar.Cam.fieldOfView = 2f * Mathf.Atan(0.35f / Vector3.Distance(mata, ke)) * Mathf.Rad2Deg;
        var arah = Quaternion.LookRotation(ke - mata);
        var a = layar.Potret(mata, arah, false);
        var b = layar.Potret(mata, arah, true);
        int n = 0;
        foreach (int i in layar.Berubah(a, b))
        {
            int p = layar.Nomor(a[i]), q = layar.Nomor(b[i]);
            if (p == q || p != nomor && q != nomor) continue;
            n++;
            int lain = p == nomor ? q : p;
            if (lain >= 0) lawan.Add(LayarBernomor.Nama(layar.Benda[lain].transform));
        }
        return n;
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator KertasDanLisTidakBerkedip()
    {
        yield return SiapkanPemain(3);
        foreach (var f in Builder.Furniture) f.Interact();
        yield return new WaitForSeconds(1.6f);
        using var layar = new LayarBernomor(~0, 0.05f, 80f, 60f);
        layar.Bernomor(true);
        var salah = new List<string>();
        int kertas = 0, tiang = 0;
        for (int i = 0; i < layar.Benda.Length; i++)
        {
            var r = layar.Benda[i];
            var kotak = r.bounds;
            var lawan = new List<string>();
            int n;
            // Lembaran yang rebah: kertas, kartu pos, dan gambar anak.
            if (kotak.size.y < 0.006f && kotak.size.x < 0.6f && kotak.size.z < 0.6f && kotak.center.y < 1.6f)
            {
                kertas++;
                n = Berganti(layar, i, kotak.center + new Vector3(0.12f, 0.45f, 0.1f), kotak.center, lawan);
                // Dari seberang ruangan, selisih setipis rambut pun sudah tidak terbedakan.
                for (int k = 0; k < 4; k++)
                    n = Mathf.Max(n, Berganti(layar, i, kotak.center + Quaternion.Euler(0, 35 + k * 90, 0) * new Vector3(0, 1.2f, 3.4f), kotak.center, lawan));
            }
            else if (r.name == "Lis" && r.transform.parent.name.StartsWith("Tiang") && kotak.center.y < 1f && tiang < 40)
            {
                tiang++;
                n = Mathf.Max(Berganti(layar, i, kotak.center + new Vector3(0.7f, 1f, 0.9f), kotak.center, lawan),
                    Berganti(layar, i, kotak.center + new Vector3(-0.8f, 1f, -0.7f), kotak.center, lawan));
            }
            else continue;
            if (n > 40) salah.Add($"{LayarBernomor.Nama(r.transform)}: {n} piksel, dengan {string.Join(", ", lawan.Distinct().Take(3))}");
            if ((kertas + tiang) % 10 == 0) yield return null;
        }
        Assert.Greater(kertas, 30, "tidak ada kertas yang diperiksa");
        Assert.Greater(tiang, 10, "tidak ada tiang yang diperiksa");
        Assert.IsEmpty(salah, $"{salah.Count} dari {kertas} kertas dan {tiang} tiang:\n" + string.Join("\n", salah.Take(12)));
    }
}
