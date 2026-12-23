using System.Collections;
using System.Linq;
using NUnit.Framework;
using SeventhFloor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

public class LockerTests : AngelTestBase
{
    PlayerHiding sembunyi;
    Locker loker;

    IEnumerator SiapkanLoker()
    {
        yield return Siapkan();
        interactor.GetComponent<CharacterController>().enabled = true;
        interactor.gameObject.AddComponent<PlayerMovement>();
        sembunyi = interactor.gameObject.AddComponent<PlayerHiding>();
        yield return null;
        // Loker lorong: Angel bisa berdiri lurus di depannya.
        loker = Locker.All.First(l => Physics.Raycast(l.exit.position + Vector3.up, l.transform.forward, out var hit) == false || hit.distance > 1.5f);
    }

    void DiDepanLoker() => interactor.GetComponent<PlayerMovement>().Teleport(loker.exit.position, loker.exit.rotation);

    static IEnumerator Sampai(System.Func<bool> syarat, float batas)
    {
        for (float t = 0; t < batas && !syarat(); t += Time.deltaTime) yield return null;
    }

    [UnityTest]
    public IEnumerator SepuluhLokerBisaDicapai()
    {
        for (int s = 0; s < 20; s++)
        {
            Builder.Build(s, s);
            yield return null;
            Assert.AreEqual(10, Locker.All.Count, $"seed {s}");
            int diRuangan = 0;
            foreach (var l in Locker.All)
            {
                var sel = new Vector2Int(
                    Mathf.RoundToInt(l.exit.position.x / FloorLayout.CellSize + (FloorLayout.Size - 1) * 0.5f),
                    Mathf.RoundToInt(l.exit.position.z / FloorLayout.CellSize + (FloorLayout.Size - 1) * 0.5f));
                if (Builder.Layout.RoomAt(sel) != null) diRuangan++;
                Assert.IsTrue(NavMesh.SamplePosition(l.exit.position, out var kaki, 0.3f, NavMesh.AllAreas), $"seed {s} {l.transform.position}: titik keluar terhalang");
                var jalur = new NavMeshPath();
                NavMesh.CalculatePath(Builder.PlayerSpawn, kaki.position, NavMesh.AllAreas, jalur);
                Assert.AreEqual(NavMeshPathStatus.PathComplete, jalur.status, $"seed {s} {l.transform.position}");
                foreach (var pintu in Door.All)
                    Assert.Greater(Vector3.Distance(pintu.transform.position, l.transform.position), 1.2f, $"seed {s}: loker menutupi pintu");
            }
            Assert.GreaterOrEqual(diRuangan, 6, $"seed {s}");
        }
    }

    [UnityTest]
    public IEnumerator MasukTanpaTerlihatAman()
    {
        yield return SiapkanLoker();
        DiDepanLoker();
        angel.Relocate(Builder.FarPointFrom(loker.eye.position));
        sembunyi.Enter(loker);
        angel.BeginHunt();
        yield return null;
        Noise.Emit(loker.exit.position, 60f);
        Time.timeScale = 6f;
        bool sampai = false;
        for (float t = 0; t < 45; t += Time.deltaTime)
        {
            if (Vector3.Distance(angel.transform.position, loker.exit.position) < 3) sampai = true;
            if (sampai && angel.State == AngelState.Patrol) break;
            yield return null;
        }
        Assert.IsTrue(sampai, "Angel tidak pernah memeriksa sekitar loker");
        Assert.AreEqual(AngelState.Patrol, angel.State, "Angel tidak menyerah");
        Assert.IsTrue(sembunyi.IsHidden);
        Assert.AreEqual(3, RunSession.Current.Lives);
    }

    [UnityTest]
    public IEnumerator MasukSaatTerlihatDitarikKeluarSekali()
    {
        yield return SiapkanLoker();
        DiDepanLoker();
        var depan = Builder.NearestWalkable(loker.exit.position + loker.transform.forward * 2.2f);
        angel.Relocate(depan);
        angel.transform.rotation = Quaternion.LookRotation(-loker.transform.forward);
        interactor.transform.rotation = Quaternion.LookRotation(-loker.transform.forward);
        Physics.SyncTransforms();
        angel.BeginHunt();
        yield return null;
        yield return null;
        Assert.AreEqual(AngelState.Chase, angel.State);
        sembunyi.Enter(loker);
        yield return Sampai(() => RunSession.Current.Lives < 3, 5f);
        Assert.AreEqual(2, RunSession.Current.Lives);
        Assert.IsFalse(sembunyi.IsHidden);
        Assert.IsFalse(sembunyi.PullOut(), "tidak bisa ditarik dua kali");
        Assert.IsTrue(interactor.GetComponent<CharacterController>().enabled);
        Assert.IsFalse(interactor.GetComponent<PlayerMovement>().Hidden);
        yield return new WaitForSeconds(0.5f);
        Assert.AreEqual(2, RunSession.Current.Lives);
    }

    [UnityTest]
    public IEnumerator PemakaianKetigaDitemukanSaatDiburu()
    {
        yield return SiapkanLoker();
        for (int i = 0; i < 2; i++)
        {
            Assert.IsFalse(loker.scratches.activeSelf);
            sembunyi.Enter(loker);
            yield return new WaitForSeconds(0.7f);
            sembunyi.Leave();
        }
        Assert.IsTrue(loker.scratches.activeSelf, "goresan tidak muncul");
        yield return Sampai(() => ui.messageText.text == "Loker ini tidak akan menahannya lagi", 6f);
        Assert.AreEqual("Loker ini tidak akan menahannya lagi", ui.messageText.text);
        angel.Relocate(Builder.FarPointFrom(loker.eye.position));
        sembunyi.Enter(loker);
        angel.BeginHunt();
        yield return null;
        Noise.Emit(loker.exit.position, 60f);
        Time.timeScale = 6f;
        yield return Sampai(() => RunSession.Current.Lives < 3, 40f);
        Assert.AreEqual(2, RunSession.Current.Lives);
        Assert.IsFalse(sembunyi.IsHidden);
    }

    [UnityTest]
    public IEnumerator KunciKetigaMerusakSemuaLokerDanMengeluarkanPemain()
    {
        yield return SiapkanLoker();
        sembunyi.Enter(loker);
        yield return new WaitForSeconds(0.2f);
        for (int i = 0; i < 3; i++) RunSession.Current.TakeKey();
        Assert.IsFalse(sembunyi.IsHidden);
        Assert.IsTrue(Locker.All.All(l => l.Broken));
        loker.Interact();
        Assert.IsFalse(sembunyi.IsHidden);
        Assert.AreEqual("Tidak ada lagi tempat bersembunyi", ui.messageText.text);
    }

    [UnityTest]
    public IEnumerator TatapanDariLokerTidakMembekukan()
    {
        yield return SiapkanLoker();
        sembunyi.Enter(loker);
        yield return new WaitForSeconds(0.7f);
        angel.Relocate(Builder.NearestWalkable(loker.exit.position + loker.transform.forward));
        angel.BeginHunt();
        yield return null;
        yield return null;
        Assert.IsFalse(angel.Frozen);
        Assert.AreEqual(3, RunSession.Current.Lives);
    }

    [UnityTest]
    public IEnumerator MasukDanKeluarDenganTombol()
    {
        yield return SiapkanLoker();
        DiDepanLoker();
        interactor.view.LookAt(loker.transform.position + Vector3.up * 1.2f);
        Physics.SyncTransforms();
        Assert.IsTrue(interactor.TryInteract());
        Assert.IsTrue(sembunyi.IsHidden);
        yield return new WaitForSeconds(0.8f);
        Assert.Less(Vector3.Distance(interactor.view.position, loker.eye.position), 0.05f);
        Assert.AreEqual("E - Keluar", ui.promptText.text);
        Time.timeScale = 0f;
        Assert.IsFalse(interactor.TryInteract(), "tidak boleh keluar saat pause");
        Time.timeScale = 1f;
        Assert.IsTrue(interactor.TryInteract());
        Assert.IsFalse(sembunyi.IsHidden);
        yield return new WaitForSeconds(0.3f);
        Assert.Greater(interactor.transform.position.y, 0.5f, "jatuh menembus lantai");
        Assert.Less(Vector3.Distance(interactor.transform.position, loker.exit.position), 1.3f);
    }
}
