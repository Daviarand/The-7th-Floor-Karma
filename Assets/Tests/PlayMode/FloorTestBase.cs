using System.Collections;
using NUnit.Framework;
using SeventhFloor;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>Menyiapkan lantai kosong tanpa scene, lalu membersihkannya lagi.</summary>
public abstract class FloorTestBase
{
    protected FloorBuilder Builder;
    protected PlayerInteractor interactor;
    protected NotificationUI ui;

    protected IEnumerator SiapkanPemain(int seed = 1)
    {
        Builder.Build(seed, seed);
        var player = new GameObject("Pemain Uji") { tag = "Player" };
        var cc = player.AddComponent<CharacterController>();
        cc.radius = 0.35f;
        cc.height = 1.8f;
        var cam = new GameObject("Kamera").AddComponent<Camera>();
        cam.transform.SetParent(player.transform, false);
        cam.transform.localPosition = Vector3.up * 0.6f;
        interactor = player.AddComponent<PlayerInteractor>();
        interactor.view = cam.transform;

        ui = new GameObject("UI Uji").AddComponent<NotificationUI>();
        ui.messageText = new GameObject("Pesan").AddComponent<TextMeshProUGUI>();
        ui.objectiveText = new GameObject("Tujuan").AddComponent<TextMeshProUGUI>();
        ui.promptText = new GameObject("Petunjuk").AddComponent<TextMeshProUGUI>();
        yield return null;
    }

    /// <summary>Berdiri di depan benda dan menatapnya.</summary>
    protected IEnumerator Tatap(Vector3 target, Vector3 dari)
    {
        interactor.GetComponent<CharacterController>().enabled = false;
        interactor.transform.position = dari - Vector3.up * 0.6f;
        interactor.view.LookAt(target);
        Physics.SyncTransforms();
        yield return null;
        yield return null;
    }

    [UnitySetUp]
    public IEnumerator SiapkanLantai()
    {
        Time.timeScale = 1f;
        RunSession.NewGame(1);
        RunSession.BeginRun();
#if UNITY_EDITOR
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Floor7/Lantai7.prefab");
        Assert.IsNotNull(prefab, "Jalankan Floor7Setup.CreatePrefabs dulu");
        Builder = Object.Instantiate(prefab).GetComponent<FloorBuilder>();
#endif
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator Bersihkan()
    {
        Time.timeScale = 1f;
        foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            if (go.GetComponent("PlaymodeTestsController") == null && !go.name.Contains("tests runner")) Object.Destroy(go);
        yield return null;
    }
}
