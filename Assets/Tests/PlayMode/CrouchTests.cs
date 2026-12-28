using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using SeventhFloor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class CrouchTests : AngelTestBase
{
    PlayerMovement gerak;
    CharacterController badan;

    /// <summary>Tombol tidak bisa ditekan dari tes, jadi langkahnya dijalankan langsung.</summary>
    IEnumerator SiapkanJongkok()
    {
        yield return Siapkan();
        angel.StopHunt();
        badan = interactor.GetComponent<CharacterController>();
        badan.enabled = true;
        gerak = interactor.gameObject.AddComponent<PlayerMovement>();
        yield return null;
        gerak.enabled = false;
        var (p, arah) = Lurus(3);
        gerak.Teleport(p, Quaternion.LookRotation(arah));
        yield return Jalan(Vector2.zero, false, false, 0.2f);
    }

    IEnumerator Jalan(Vector2 arah, bool lari, bool jongkok, float detik)
    {
        for (float t = 0; t < detik; t += Time.deltaTime)
        {
            gerak.Walk(arah, lari, jongkok, Time.deltaTime);
            yield return null;
        }
    }

    float Kaki => interactor.transform.position.y + badan.center.y - badan.height / 2;

    [UnityTest]
    public IEnumerator JongkokMenurunkanBadanTanpaMengangkatKaki()
    {
        yield return SiapkanJongkok();
        float mata = interactor.view.position.y, kaki = Kaki;
        yield return Jalan(Vector2.zero, false, true, 0.5f);
        Assert.IsTrue(gerak.Crouching);
        Assert.Less(interactor.view.position.y, mata - 0.55f);
        Assert.Greater(interactor.view.position.y, 0.6f);
        Assert.Less(badan.height, 1.25f);
        Assert.AreEqual(kaki, Kaki, 0.03f);
        yield return Jalan(Vector2.zero, false, false, 0.5f);
        Assert.IsFalse(gerak.Crouching);
        Assert.AreEqual(mata, interactor.view.position.y, 0.03f);
        Assert.AreEqual(1.8f, badan.height, 0.001f);
    }

    [UnityTest]
    public IEnumerator JongkokLambatDanTidakBisaSambilLari()
    {
        yield return SiapkanJongkok();
        yield return Jalan(Vector2.zero, false, true, 0.4f);
        // Menghadap ke arah yang kosong, supaya tidak tertahan perabot lorong.
        var kosong = Enumerable.Range(0, 24).Select(i => Quaternion.Euler(0, i * 15f, 0))
            .First(q => !Physics.CapsuleCast(interactor.transform.position + Vector3.down * 0.45f, interactor.transform.position, 0.36f, q * Vector3.forward, 2.2f));
        interactor.transform.rotation = kosong;
        var awal = interactor.transform.position;
        yield return Jalan(Vector2.up, true, true, 1f);
        float jarak = Vector3.Distance(awal, interactor.transform.position);
        Assert.AreEqual(gerak.crouchSpeed, jarak, 0.25f);
        Assert.Less(gerak.crouchSpeed, gerak.walkSpeed * 0.6f);
    }

    [UnityTest]
    public IEnumerator LangkahJongkokHampirTanpaSuara()
    {
        yield return SiapkanJongkok();
        float terkeras = 0f;
        Action<Vector3, float> dengar = (_, r) => terkeras = Mathf.Max(terkeras, r);
        Noise.Emitted += dengar;
        try
        {
            yield return Jalan(Vector2.up, false, false, 0.6f);
            Assert.AreEqual(Noise.Walk, terkeras);
            yield return Jalan(Vector2.zero, false, true, 0.4f);
            terkeras = 0f;
            yield return Jalan(Vector2.up, true, true, 1f);
            Assert.Greater(terkeras, 0f);
            // Lebih kecil dari jarak sentuhnya, jadi ia tidak pernah menoleh karena langkah ini.
            Assert.Less(terkeras, angel.touchDistance);
        }
        finally { Noise.Emitted -= dengar; }
    }

    [UnityTest]
    public IEnumerator TetapJongkokSelamaTerhalangDiAtas()
    {
        yield return SiapkanJongkok();
        yield return Jalan(Vector2.zero, false, true, 0.4f);
        var papan = GameObject.CreatePrimitive(PrimitiveType.Cube);
        papan.transform.position = interactor.transform.position + Vector3.up * 0.5f;
        papan.transform.localScale = new Vector3(1.5f, 0.1f, 1.5f);
        Physics.SyncTransforms();
        yield return Jalan(Vector2.zero, false, false, 0.5f);
        Assert.IsTrue(gerak.Crouching, "berdiri menembus papan");
        Object.DestroyImmediate(papan);
        yield return Jalan(Vector2.zero, false, false, 0.5f);
        Assert.IsFalse(gerak.Crouching);
    }

    [UnityTest]
    public IEnumerator AngelTidakMelihatYangJongkokDiBalikMeja()
    {
        yield return SiapkanJongkok();
        var (p, arah) = Lurus(3);
        var meja = GameObject.CreatePrimitive(PrimitiveType.Cube);
        meja.transform.position = p + arah * 0.9f + Vector3.up * 0.39f;
        meja.transform.rotation = Quaternion.LookRotation(arah);
        meja.transform.localScale = new Vector3(2f, 0.78f, 0.8f);

        IEnumerator Lihat(bool jongkok)
        {
            angel.StopHunt();
            Letakkan(p + arah * 7f, -arah, p, -arah);
            yield return Jalan(Vector2.zero, false, jongkok, 0.4f);
            angel.Relocate(p + arah * 7f);
            angel.transform.rotation = Quaternion.LookRotation(-arah);
            Physics.SyncTransforms();
            angel.BeginHunt();
            yield return null;
            yield return null;
        }
        yield return Lihat(true);
        Assert.AreEqual(AngelState.Patrol, angel.State, "jongkok di balik meja masih terlihat");
        yield return Lihat(false);
        Assert.AreEqual(AngelState.Chase, angel.State, "berdiri di balik meja seharusnya terlihat");
        Object.DestroyImmediate(meja);
        yield return Lihat(true);
        Assert.AreEqual(AngelState.Chase, angel.State, "jongkok di tempat terbuka seharusnya terlihat");
    }

    [UnityTest]
    public IEnumerator MasukLokerSambilJongkokMatanyaTetapDiCelah()
    {
        yield return SiapkanJongkok();
        var sembunyi = interactor.gameObject.AddComponent<PlayerHiding>();
        yield return null;
        var loker = Locker.All.First();
        gerak.Teleport(loker.exit.position, loker.exit.rotation);
        yield return Jalan(Vector2.zero, false, true, 0.4f);
        var sebelum = interactor.view.position;
        sembunyi.Enter(loker);
        Assert.Less(Vector3.Distance(sebelum, interactor.view.position), 0.03f, "kamera meloncat");
        yield return new WaitForSeconds(0.9f);
        Assert.Less(Vector3.Distance(interactor.view.position, loker.eye.position), 0.05f);
        Assert.IsFalse(gerak.Crouching);
        sembunyi.Leave();
        yield return Jalan(Vector2.zero, false, false, 0.2f);
        Assert.AreEqual(0f, Kaki, 0.15f);
    }

    [UnityTest]
    public IEnumerator PerabotRendahBisaDibukaSambilJongkok()
    {
        yield return SiapkanJongkok();
        yield return Jalan(Vector2.zero, false, true, 0.4f);
        float tinggi = interactor.view.position.y;
        Physics.SyncTransforms();
        var gagal = Builder.Furniture.Where(f => f.Aim.y < 1.2f && TempatMembuka(f) != null && TempatMembuka(f, tinggi) == null)
            .Select(f => $"{f.Room} {f.body.name} {f.label} {f.Aim:F1}").ToArray();
        Assert.IsEmpty(gagal, string.Join("\n", gagal));
    }

    [UnityTest]
    public IEnumerator GempaTidakMembuatnyaBerdiri()
    {
        yield return SiapkanJongkok();
        var getar = interactor.view.gameObject.AddComponent<CameraShake>();
        yield return Jalan(Vector2.zero, false, true, 0.4f);
        float mata = interactor.view.localPosition.y;
        getar.Shake(0.3f, 0.05f);
        yield return Jalan(Vector2.zero, false, true, 0.6f);
        Assert.AreEqual(mata, interactor.view.localPosition.y, 0.005f);
        yield return Jalan(Vector2.zero, false, false, 0.5f);
        getar.Shake(0.2f, 0.05f);
        yield return Jalan(Vector2.zero, false, false, 0.5f);
        Assert.AreEqual(0.6f, interactor.view.localPosition.y, 0.005f);
    }
}
