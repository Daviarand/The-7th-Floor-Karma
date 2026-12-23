using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SeventhFloor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

public class AngelTests : FloorTestBase
{
    AngelAI angel;

    IEnumerator Siapkan()
    {
        yield return SiapkanPemain();
        interactor.GetComponent<CharacterController>().enabled = false;
        var go = new GameObject("Angel Uji");
        go.AddComponent<NavMeshAgent>().enabled = false;
        angel = go.AddComponent<AngelAI>();
        yield return null;
        yield return null;
    }

    void Letakkan(Vector3 posisiAngel, Vector3 arahAngel, Vector3 posisiPemain, Vector3 arahPemain)
    {
        angel.Relocate(posisiAngel);
        angel.transform.rotation = Quaternion.LookRotation(arahAngel);
        interactor.transform.position = posisiPemain + Vector3.up * 0.98f;
        interactor.transform.rotation = Quaternion.LookRotation(arahPemain);
        interactor.view.localRotation = Quaternion.identity;
        Physics.SyncTransforms();
    }

    /// <summary>Mencari deretan sel terbuka lurus, misalnya lorong.</summary>
    (Vector3 awal, Vector3 arah) Lurus(int sel)
    {
        var l = Builder.Layout;
        for (int x = 0; x < FloorLayout.Size; x++)
            for (int y = 0; y < FloorLayout.Size; y++)
                foreach (var d in FloorLayout.Directions)
                {
                    var c = new Vector2Int(x, y);
                    bool cocok = l.RoomAt(c) == null;
                    for (int i = 0; i < sel - 1 && cocok; i++, c += d)
                        cocok = FloorLayout.InBounds(c + d) && l.RoomAt(c + d) == null && l.GetEdge(c, d) == EdgeType.Open;
                    if (cocok) return (l.CellCenter(new Vector2Int(x, y)), new Vector3(d.x, 0, d.y));
                }
        Assert.Fail("tidak ada lorong lurus");
        return default;
    }

    (Vector3 tengah, Vector3 arah) Sisi(EdgeType jenis)
    {
        var l = Builder.Layout;
        for (int x = 0; x < FloorLayout.Size; x++)
            for (int y = 0; y < FloorLayout.Size; y++)
                foreach (var d in new[] { Vector2Int.right, Vector2Int.up })
                {
                    var c = new Vector2Int(x, y);
                    if (FloorLayout.InBounds(c + d) && l.GetEdge(c, d) == jenis && (l.RoomAt(c) == null || l.RoomAt(c + d) == null))
                        return ((l.CellCenter(c) + l.CellCenter(c + d)) / 2, new Vector3(d.x, 0, d.y));
                }
        Assert.Fail("sisi tidak ditemukan");
        return default;
    }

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
        yield return new WaitForSeconds(1.5f);
        Assert.Greater(Vector3.Dot(angel.transform.position - tengah, arah), 0.5f, "Angel tidak lewat");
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
