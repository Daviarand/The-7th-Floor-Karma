using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Build Windows ke folder "Build The 7th Floor" di sebelah folder proyek.</summary>
public static class Floor7Build
{
    [MenuItem("Floor7/4. Build Windows")]
    public static void Windows()
    {
        // Menu utama harus menjadi scene pertama agar permainan dimulai dari sana.
        string[] order = { "MainMenuScene", "IntroCutscene", "MainScene", "OutroCutscene" };
        EditorBuildSettings.scenes = order.Select(n => new EditorBuildSettingsScene($"Assets/Scenes/{n}.unity", true)).ToArray();

        string dir = System.Environment.GetEnvironmentVariable("FLOOR7_BUILD_DIR");
        if (string.IsNullOrEmpty(dir)) dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Build The 7th Floor"));
        var report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, Path.Combine(dir, "The7thFloorKarma.exe"),
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        var s = report.summary;
        Debug.Log($"Floor7: Build {s.result}, {s.totalSize / 1048576} MB, {s.totalErrors} error, {dir}");
        if (Application.isBatchMode && s.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
