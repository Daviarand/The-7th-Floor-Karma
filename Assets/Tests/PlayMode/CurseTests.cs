using System.Collections;
using System.Linq;
using NUnit.Framework;
using SeventhFloor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

public class CurseTests : FloorTestBase
{
    static float Sebaran => Shader.GetGlobalFloat("_F7Curse");
    CurseDirector Kutukan => Builder.GetComponent<CurseDirector>();
    CurseLamp[] Lampu => Builder.GetComponentsInChildren<CurseLamp>();

    static IEnumerator SampaiTenang(CurseDirector k)
    {
        for (float t = 0; t < 8f && !(Mathf.Approximately(k.Level, CurseDirector.Levels[k.Stage]) && t > 1.2f); t += Time.deltaTime) yield return null;
    }

    [UnityTest]
    public IEnumerator TahapMengikutiKunciDanLampuBerubahMenjadiApi()
    {
        Builder.Build(1, 1);
        yield return null;
        Time.timeScale = 4f;
        int[] api = new int[4];
        for (int tahap = 0; tahap <= 3; tahap++)
        {
            if (tahap > 0) RunSession.Current.TakeKey();
            yield return SampaiTenang(Kutukan);
            Assert.AreEqual(tahap, Kutukan.Stage);
            Assert.AreEqual(CurseDirector.Levels[tahap], Sebaran, 0.001f);
            api[tahap] = Lampu.Count(l => l.IsFire);
        }
        Assert.AreEqual(0, api[0]);
        Assert.AreEqual(0, api[1]);
        Assert.AreEqual(Lampu.Length * 0.5f, api[2], 1f);
        Assert.AreEqual(Lampu.Length, api[3]);
    }

    [UnityTest]
    public IEnumerator DuaKunciBerdekatanBerakhirDiTahapDua()
    {
        Builder.Build(2, 2);
        yield return null;
        RunSession.Current.TakeKey();
        yield return new WaitForSeconds(0.55f);
        RunSession.Current.TakeKey();
        Time.timeScale = 4f;
        yield return SampaiTenang(Kutukan);
        Assert.AreEqual(2, Kutukan.Stage);
        Assert.AreEqual(CurseDirector.Levels[2], Sebaran, 0.001f);
        Assert.IsFalse(Builder.GetComponent<LampEffects>().Dark, "lampu tertinggal padam");
        Assert.Greater(Lampu.Count(l => l.IsFire), 0);
    }

    [UnityTest]
    public IEnumerator KutukanTidakMengubahColliderAtauJalur()
    {
        Builder.Build(3, 3);
        yield return null;
        string Sidik() => string.Join("|", Builder.GetComponentsInChildren<Collider>().Where(c => c.GetComponentInParent<Locker>() == null)
            .Select(c => $"{c.name}{c.bounds.center:F2}{c.bounds.size:F2}{c.isTrigger}").OrderBy(x => x));
        var sebelum = Sidik();
        int segitiga = NavMesh.CalculateTriangulation().indices.Length;
        Kutukan.SetStage(3, true);
        yield return null;
        Assert.AreEqual(sebelum, Sidik());
        Assert.AreEqual(segitiga, NavMesh.CalculateTriangulation().indices.Length);
        Assert.IsTrue(Builder.GetComponentsInChildren<CurseProp>().Length > 5, "tidak ada puing");
        Assert.IsFalse(Builder.GetComponentsInChildren<CurseProp>(true).Any(p => p.GetComponentInChildren<Collider>(true) != null));
    }

    [UnityTest]
    public IEnumerator LenteraIkutPadamDanDimatikanSaatJauh()
    {
        Builder.Build(1, 1);
        yield return null;
        Kutukan.SetStage(3, true);
        yield return null;
        yield return null;
        var lampu = Lampu[0];
        Assert.Greater(lampu.source.intensity, 1f);
        Assert.IsTrue(lampu.flames.isEmitting);
        Builder.GetComponent<BlackoutDirector>().Trigger(0.05f, 0.4f);
        yield return new WaitForSeconds(0.25f);
        Assert.AreEqual(0f, lampu.source.intensity);
        Assert.IsFalse(lampu.flames.isEmitting);
        yield return new WaitForSeconds(0.4f);
        Assert.Greater(lampu.source.intensity, 1f);
        lampu.source.enabled = false;
        yield return null;
        Assert.IsFalse(lampu.flames.isEmitting);
    }

    [UnityTest]
    public IEnumerator FotoIbuAdaSatuDanBerubahTiapTahap()
    {
        Builder.Build(4, 4);
        yield return null;
        var foto = Builder.GetComponentsInChildren<CursePhoto>().Single();
        var gambar = new System.Collections.Generic.HashSet<Material>();
        for (int i = 0; i < 4; i++)
        {
            Kutukan.SetStage(i, true);
            gambar.Add(foto.picture.sharedMaterial);
        }
        Assert.AreEqual(4, gambar.Count);
    }

    [UnityTest]
    public IEnumerator SuaraLatarMengikutiTahap()
    {
        Builder.Build(1, 1);
        yield return null;
        var latar = Builder.GetComponent<Ambience>();
        Kutukan.SetStage(3, true);
        Time.timeScale = 6f;
        yield return new WaitForSeconds(4f);
        Assert.AreEqual(3, latar.Loudest);
    }

    [UnityTest]
    public IEnumerator SebaranKembaliNolSaatLantaiDihancurkan()
    {
        Builder.Build(1, 1);
        yield return null;
        Kutukan.SetStage(3, true);
        Assert.AreEqual(1f, Sebaran);
        Object.Destroy(Builder.gameObject);
        yield return null;
        Assert.AreEqual(0f, Sebaran);
    }
}
