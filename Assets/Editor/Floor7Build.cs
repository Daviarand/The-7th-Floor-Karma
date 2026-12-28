using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Build Windows ke folder "Build The 7th Floor" di sebelah folder proyek.</summary>
public static class Floor7Build
{
    [MenuItem("Floor7/4. Build Windows")]
    public static void Windows() => Build("Build The 7th Floor");

    /// <summary>Sama, tetapi tanpa tombol DEVELOPER.</summary>
    [MenuItem("Floor7/4b. Build untuk Expo")]
    public static void Expo() => Build("Build The 7th Floor (Expo)", "FLOOR7_EXPO");

    public static void SetScenes()
    {
        string[] order = { "MainMenuScene", "IntroCutscene", "MainScene", "OutroCutscene", "EndingScene" };
        EditorBuildSettings.scenes = order.Select(n => new EditorBuildSettingsScene($"Assets/Scenes/{n}.unity", true)).ToArray();
    }

    /// <summary>
    /// Game Windows memakai Direct3D 11. Direct3D 12 di Unity 6000.2.7f2 menumpuk memori selama di labirin
    /// sampai kartu grafis berhenti merespons.
    /// </summary>
    public static void SetGraphics()
    {
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
        AssetDatabase.SaveAssets();
    }

    static void Build(string folder, params string[] defines)
    {
        // Menu utama menjadi scene pertama agar permainan dimulai dari sana.
        SetScenes();
        SetGraphics();

        string dir = System.Environment.GetEnvironmentVariable("FLOOR7_BUILD_DIR");
        if (string.IsNullOrEmpty(dir)) dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../..", folder));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Select(s => s.path).ToArray(),
            locationPathName = Path.Combine(dir, "The7thFloorKarma.exe"),
            target = BuildTarget.StandaloneWindows64,
            extraScriptingDefines = defines
        });
        var s = report.summary;
        Debug.Log($"Floor7: Build {s.result}, {s.totalSize / 1048576} MB, {s.totalErrors} error, {dir}");
        if (Application.isBatchMode && s.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
