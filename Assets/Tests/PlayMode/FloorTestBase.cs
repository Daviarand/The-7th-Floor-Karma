using System.Collections;
using System.Linq;
using NUnit.Framework;
using SeventhFloor;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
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

    protected static Vector2Int Sel(Vector3 p) => new Vector2Int(
        Mathf.RoundToInt(p.x / FloorLayout.CellSize + (FloorLayout.Size - 1) * 0.5f),
        Mathf.RoundToInt(p.z / FloorLayout.CellSize + (FloorLayout.Size - 1) * 0.5f));

    protected static Vector3 Tengah(Searchable perabot) => perabot.transform.Find("Area Tatap").GetComponent<BoxCollider>().bounds.center;

    /// <summary>Letak mata yang terjangkau dan tatapannya mengenai perabot ini lebih dulu; null bila tidak ada.</summary>
    protected Vector3? TempatMembuka(Searchable perabot)
    {
        var tengah = Tengah(perabot);
        var jalur = new NavMeshPath();
        for (float r = 0.6f; r <= 2.2f; r += 0.2f)
            for (int i = 0; i < 24; i++)
            {
                var kaki = new Vector3(tengah.x, 0, tengah.z) + Quaternion.Euler(0, i * 15f, 0) * Vector3.forward * r;
                if (!NavMesh.SamplePosition(kaki, out var pijak, 0.15f, NavMesh.AllAreas) || Builder.Layout.RoomAt(Sel(pijak.position))?.Type != perabot.Room) continue;
                var mata = new Vector3(pijak.position.x, 1.58f, pijak.position.z);
                if (Sasaran(mata, tengah) != perabot) continue;
                NavMesh.CalculatePath(Builder.PlayerSpawn, pijak.position, NavMesh.AllAreas, jalur);
                if (jalur.status == NavMeshPathStatus.PathComplete) return mata;
            }
        return null;
    }

    // Aturan yang sama dengan PlayerInteractor.
    static IInteractable Sasaran(Vector3 mata, Vector3 ke)
    {
        foreach (var kena in Physics.RaycastAll(mata, ke - mata, 2.5f, ~0, QueryTriggerInteraction.Collide).OrderBy(h => h.distance))
        {
            var benda = kena.collider.GetComponentInParent<IInteractable>();
            if (benda != null && benda.CanInteract && !(benda is Searchable s && !s.CanOpenFrom(mata))) return benda;
            if (!kena.collider.isTrigger) return null;
        }
        return null;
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
