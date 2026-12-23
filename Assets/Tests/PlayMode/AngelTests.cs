using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SeventhFloor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

public class AngelTests : AngelTestBase
{
    [UnityTest]
    public IEnumerator MembekuSaatDitatapDanMengejarSaatBerpaling()
    {
        yield return Siapkan();
        var (p, arah) = Lurus(3);
        Letakkan(p + arah * 8, -arah, p, arah);
        angel.BeginHunt();
        yield return null;
        var awal = angel.transform.position;
        yield return new WaitForSeconds(0.7f);
        Assert.IsTrue(angel.Frozen);
        Assert.Less(Vector3.Distance(awal, angel.transform.position), 0.02f);

        interactor.transform.rotation = Quaternion.LookRotation(-arah);
        yield return new WaitForSeconds(0.7f);
        Assert.AreEqual(AngelState.Chase, angel.State);
        Assert.Less(angel.DistanceToPlayer, 6.5f);
    }

    [UnityTest]
    public IEnumerator TidakTahuPemainDiBalikDinding()
    {
        yield return Siapkan();
        var (tengah, arah) = Sisi(EdgeType.Wall);
        Letakkan(tengah - arah * 2, arah, tengah + arah * 2, arah);
        angel.BeginHunt();
        for (float t = 0; t < 1f; t += Time.deltaTime)
        {
            Assert.AreEqual(AngelState.Patrol, angel.State);
            yield return null;
        }
        Assert.AreEqual(3, RunSession.Current.Lives);
    }

    [UnityTest]
    public IEnumerator MendengarHanyaDalamJangkauan()
    {
        yield return Siapkan();
        var (p, arah) = Lurus(3);
        angel.Relocate(p);
        angel.transform.rotation = Quaternion.LookRotation(-arah);
        interactor.transform.position = Builder.FarPointFrom(p + Vector3.up * 1.7f) + Vector3.up;
        Physics.SyncTransforms();
        angel.BeginHunt();
        yield return null;
        Noise.Emit(p + arah * 8, 5f);
        yield return null;
        Assert.AreEqual(AngelState.Patrol, angel.State);
        Noise.Emit(p + arah * 8, 12f);
        yield return null;
        Assert.AreEqual(AngelState.Investigate, angel.State);
        yield return new WaitForSeconds(1.5f);
        Assert.Less(Vector3.Distance(angel.transform.position, p + arah * 8), 6f, "tidak mendatangi suara");
    }

    [UnityTest]
    public IEnumerator MembukaPintuTertutupSetelahJeda()
    {
        yield return Siapkan();
        var (tengah, arah) = Sisi(EdgeType.Door);
        Door pintu = null;
        foreach (var d in Door.All) if (Vector3.Distance(d.transform.position, tengah) < 0.1f) pintu = d;
        interactor.transform.position = Builder.FarPointFrom(tengah + Vector3.up * 1.7f) + Vector3.up;
        angel.Relocate(tengah - arah * 2);
        Physics.SyncTransforms();
        angel.BeginHunt();
        yield return null;
        Noise.Emit(tengah + arah * 1.8f, 12f);
        float mulai = -1, buka = -1;
        for (float t = 0; t < 5 && buka < 0; t += Time.deltaTime)
        {
            if (mulai < 0 && angel.OpeningDoor) mulai = Time.time;
            if (pintu.IsOpen) buka = Time.time;
            yield return null;
        }
        Assert.Greater(mulai, 0, "Angel tidak berhenti di pintu");
        Assert.Greater(buka, 0, "pintu tidak pernah dibuka");
        Assert.GreaterOrEqual(buka - mulai, 1.4f);
        // Setelah sampai ia mencari ke arah acak dan bisa saja kembali, jadi yang diperiksa titik terjauhnya.
        float terjauh = float.MinValue;
        for (float t = 0; t < 1.5f; t += Time.deltaTime)
        {
            terjauh = Mathf.Max(terjauh, Vector3.Dot(angel.transform.position - tengah, arah));
            yield return null;
        }
        Assert.Greater(terjauh, 0.5f, "Angel tidak lewat");
    }

    [UnityTest]
    public IEnumerator PadamMembuatnyaMendekatTanpaMelukai()
    {
        yield return Siapkan();
        var (p, arah) = Lurus(3);
        Letakkan(p + arah * 5, -arah, p, arah);
        angel.BeginHunt();
        yield return new WaitForSeconds(0.2f);
        float sebelum = angel.DistanceToPlayer;
        var padam = Builder.GetComponent<BlackoutDirector>();
        for (int i = 0; i < 4; i++)
        {
            padam.Trigger(0.1f, 0.5f);
            for (float t = 0; t < 0.7f; t += Time.deltaTime)
            {
                Assert.GreaterOrEqual(angel.DistanceToPlayer, 1.1f, "terlalu dekat saat padam");
                Assert.AreEqual(3, RunSession.Current.Lives);
                yield return null;
            }
            if (i == 0) Assert.Less(angel.DistanceToPlayer, sebelum - 0.8f, "tidak bergerak saat padam");
        }
        Assert.IsFalse(BlackoutDirector.IsDark);
        Assert.IsTrue(angel.Frozen);
    }

    [UnityTest]
    public IEnumerator DitatapLamaMemicuPadamDenganPeringatan()
    {
        yield return Siapkan();
        var (p, arah) = Lurus(3);
        Letakkan(p + arah * 8, -arah, p, arah);
        float peringatan = -1, gelap = -1;
        Builder.GetComponent<BlackoutDirector>().Warned += () => peringatan = Time.time;
        angel.BeginHunt();
        float mulai = Time.time;
        Time.timeScale = 3f;
        while (gelap < 0 && Time.time < mulai + 10f)
        {
            if (BlackoutDirector.IsDark) gelap = Time.time;
            yield return null;
        }
        Assert.Greater(gelap, 0, "lampu tidak pernah padam");
        Assert.That(peringatan - mulai, Is.InRange(3.9f, 7.3f));
        Assert.Greater(gelap - peringatan, 0.4f, "tidak ada jeda peringatan");
    }

    [UnityTest]
    public IEnumerator TandaBahayaHanyaSaatIaMendekatTanpaTerlihat()
    {
        yield return Siapkan();
        var (p, arah) = Lurus(3);
        Letakkan(p + arah * 5, -arah, p, arah);
        angel.BeginHunt();
        yield return new WaitForSeconds(0.2f);
        Assert.AreEqual(0f, angel.Threat, "sedang ditatap");
        interactor.transform.rotation = Quaternion.LookRotation(-arah);
        yield return new WaitForSeconds(0.1f);
        Assert.Greater(angel.Threat, 0.3f);
        Assert.Greater(Mathf.Abs(angel.ThreatAngle), 150f, "datang dari belakang");
        interactor.transform.rotation = Quaternion.LookRotation(Vector3.Cross(Vector3.up, arah));
        yield return null;
        yield return null;
        Assert.That(angel.ThreatAngle, Is.InRange(-120f, -60f), "datang dari kiri");
        angel.StopHunt();
        Assert.AreEqual(0f, angel.Threat);
    }

    [UnityTest]
    public IEnumerator MenyentuhPemainYangBerpaling()
    {
        yield return Siapkan();
        var (p, arah) = Lurus(3);
        Letakkan(p + arah * 4, -arah, p, -arah);
        angel.BeginHunt();
        for (float t = 0; t < 3 && RunSession.Current.Lives == 3; t += Time.deltaTime) yield return null;
        Assert.AreEqual(2, RunSession.Current.Lives);
        angel.StopHunt();
    }

    [UnityTest]
    public IEnumerator TidakMembukaPintuSaatMembeku()
    {
        yield return Siapkan();
        var (tengah, arah) = Sisi(EdgeType.Door);
        Letakkan(tengah - arah * 1f, arah, tengah - arah * 2.6f, arah);
        angel.BeginHunt();
        yield return new WaitForSeconds(2f);
        foreach (var d in Door.All) Assert.IsFalse(d.IsOpen && Vector3.Distance(d.transform.position, tengah) < 0.1f);
    }
}
