using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SeventhFloor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

/// <summary>Isi perabot yang terlihat oleh pemain harus bisa diambil dari tempat itu juga.</summary>
public class IsiTests : FloorTestBase
{
    [UnityTest, Timeout(120000)]
    public IEnumerator YangTerlihatBisaDiambil([Values(319398291, 7)] int seed)
    {
        yield return SiapkanPemain(seed);
        interactor.GetComponent<CharacterController>().enabled = false;
        interactor.transform.position = Vector3.up * 50f;
        using var layar = new LayarBernomor(~0, 0.05f, 30f, 60f, true);
        var salah = new List<string>();
        int kunci = 0;
        foreach (var tempat in Builder.Furniture.Where(f => f.Stored > 0).ToArray())
        {
            tempat.seconds = 0.03f;
            tempat.Toggle();
            yield return new WaitForSeconds(0.08f);
            layar.Bernomor(true);
            foreach (var benda in tempat.GetComponentsInChildren<MonoBehaviour>().Where(b => b is KeyItem || b is CoinItem || b is NoteItem).ToArray())
            {
                var nomor = new HashSet<int>(benda.GetComponentsInChildren<MeshRenderer>().Select(r => System.Array.IndexOf(layar.Benda, r)));
                var letak = benda.GetComponentInChildren<MeshRenderer>().bounds.center;
                int terlihat = 0, bisa = 0, terhalang = 0;
                var sebab = new List<string>();
                foreach (float tinggi in new[] { 1.68f, 0.96f })
                    for (float r = 0.4f; r <= 2f; r += 0.4f)
                        for (int i = 0; i < 12; i++)
                        {
                            var kaki = new Vector3(letak.x, 0, letak.z) + Quaternion.Euler(0, i * 30f, 0) * Vector3.forward * r;
                            if (!NavMesh.SamplePosition(kaki, out var pijak, 0.12f, NavMesh.AllAreas)) continue;
                            var mata = new Vector3(pijak.position.x, tinggi, pijak.position.z);
                            float jauh = Vector3.Distance(mata, letak);
                            if (jauh > 2.35f) continue;
                            layar.Cam.fieldOfView = 2f * Mathf.Atan(0.25f / jauh) * Mathf.Rad2Deg;
                            var gambar = layar.Potret(mata, Quaternion.LookRotation(letak - mata), false);
                            int n = 0, dekat = -1;
                            float jarak = float.MaxValue;
                            for (int p = 0; p < gambar.Length; p++)
                            {
                                if (!nomor.Contains(layar.Nomor(gambar[p]))) continue;
                                n++;
                                float d = new Vector2(p % LayarBernomor.W - LayarBernomor.W / 2, p / LayarBernomor.W - LayarBernomor.H / 2).sqrMagnitude;
                                if (d < jarak) { jarak = d; dekat = p; }
                            }
                            if (n < 900) continue;
                            terlihat++;
                            var sinar = layar.Cam.ScreenPointToRay(new Vector3(dekat % LayarBernomor.W + 0.5f, dekat / LayarBernomor.W + 0.5f));
                            interactor.view.SetPositionAndRotation(mata, Quaternion.LookRotation(sinar.direction));
                            if (interactor.FindTarget() == (IInteractable)tempat && tempat.Prompt == ((IInteractable)benda).Prompt) { bisa++; continue; }
                            var padat = Physics.RaycastAll(mata, sinar.direction, 2.5f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).Select(h => h.collider).FirstOrDefault();
                            // Mengintip lewat celah kursi atau barang lain di depannya: cukup bergeser selangkah.
                            if (padat != null && padat != tempat.solid && padat.transform.parent.name == "Perabot") terhalang++;
                            else sebab.Add($"{mata:F2} mengenai {interactor.FindTarget()?.Prompt ?? "tidak ada"} / {padat?.name}");
                        }
                if (benda is KeyItem) kunci++;
                if (sebab.Count > 0 || terhalang > terlihat * 0.1f) salah.Add($"{benda.GetType().Name} di {tempat.body.name}/{tempat.name} {tempat.Room}: {bisa}/{terlihat}, terhalang {terhalang}. {string.Join("; ", sebab.Take(4))}");
            }
            layar.Bernomor(false);
            tempat.Toggle();
            yield return new WaitForSeconds(0.08f);
        }
        Assert.AreEqual(3, kunci);
        Assert.IsEmpty(salah, string.Join("\n", salah));
    }
}
