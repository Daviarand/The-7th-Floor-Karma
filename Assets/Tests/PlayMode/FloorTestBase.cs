using System.Collections;
using NUnit.Framework;
using SeventhFloor;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>Menyiapkan lantai kosong tanpa scene, lalu membersihkannya lagi.</summary>
public abstract class FloorTestBase
{
    protected FloorBuilder Builder;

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
