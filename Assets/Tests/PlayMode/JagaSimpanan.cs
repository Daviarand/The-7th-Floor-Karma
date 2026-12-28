using NUnit.Framework;
using SeventhFloor;
using UnityEngine;

/// <summary>Simpanan dan rekor pemain di editor dikembalikan seperti semula setelah semua tes selesai.</summary>
[SetUpFixture]
public class JagaSimpanan
{
    public const string Kunci = "Floor7Simpanan";
    static readonly Difficulty[] Tingkat = { Difficulty.Easy, Difficulty.Medium, Difficulty.Hard };
    string simpanan;
    readonly float?[] rekor = new float?[3];

    [OneTimeSetUp]
    public void Catat()
    {
        simpanan = PlayerPrefs.HasKey(Kunci) ? PlayerPrefs.GetString(Kunci) : null;
        for (int i = 0; i < 3; i++) rekor[i] = Records.Best(Tingkat[i]);
        Bersihkan();
    }

    public static void Bersihkan()
    {
        PlayerPrefs.DeleteKey(Kunci);
        foreach (var t in Tingkat) PlayerPrefs.DeleteKey("Floor7Rekor" + t);
    }

    [OneTimeTearDown]
    public void Kembalikan()
    {
        Bersihkan();
        if (simpanan != null) PlayerPrefs.SetString(Kunci, simpanan);
        for (int i = 0; i < 3; i++) if (rekor[i] != null) PlayerPrefs.SetFloat("Floor7Rekor" + Tingkat[i], rekor[i].Value);
        PlayerPrefs.Save();
    }
}
