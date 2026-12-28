using NUnit.Framework;
using UnityEditor;
using UnityEngine.Rendering;

/// <summary>Pengaturan build yang tidak boleh berubah diam-diam.</summary>
public class BuildSettingsTests
{
    [Test]
    public void Windows_memakai_Direct3D11()
    {
        // Dengan Direct3D 12 di Unity 6000.2.7f2, RAM game naik terus selama di labirin (1,8 GB menjadi 4,6 GB
        // dalam 90 detik) dan kartu grafis pernah berhenti merespons. Dengan Direct3D 11 tetap sekitar 1,4 GB.
        Assert.IsFalse(PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64));
        Assert.AreEqual(new[] { GraphicsDeviceType.Direct3D11 }, PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64));
    }
}
