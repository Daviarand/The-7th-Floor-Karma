using SeventhFloor;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections; // Wajib ada untuk fitur 'Tunggu Sebentar'

public class MainMenuManager : MonoBehaviour
{
    [Header("Pengaturan Suara")]
    public AudioSource sumberSuara; // Tempat memutar suara
    public AudioClip suaraKlik;     // File suara tombolnya

    [Header("Panel")]
    public GameObject panelMenu;
    public GameObject panelSettings;
    public GameObject panelKesulitan;
    [Tooltip("Tidak ada di build expo")] public GameObject tombolDeveloper;
    public GameObject tandaDeveloper;

    bool developer, dimulai;

    void Start() => tombolDeveloper.SetActive(DevMode.Available);

    // Tombol MULAI: pilih kesulitan dulu.
    public void MainkanGame() => BukaKesulitan(false);

    /// <summary>Langsung bermain tanpa cutscene, dengan panel F1.</summary>
    public void ModeDeveloper() => BukaKesulitan(true);

    void BukaKesulitan(bool untukDeveloper)
    {
        developer = untukDeveloper;
        tandaDeveloper.SetActive(developer);
        Tampilkan(panelKesulitan);
    }

    public void Mudah() => Mulai(Difficulty.Easy);
    public void Sedang() => Mulai(Difficulty.Medium);
    public void Sulit() => Mulai(Difficulty.Hard);

    void Mulai(Difficulty tingkat)
    {
        if (dimulai) return;
        dimulai = true;
        DevMode.End();
        if (developer) DevMode.Begin();
        // Permainan baru: denah baru dan cerita kembali ke putaran pertama.
        RunSession.NewGame(Random.Range(1, int.MaxValue), tingkat);
        PlayerPrefs.SetInt("LoopCount", 0);
        PlayerPrefs.Save();
        StartCoroutine(JedaPindahScene());
    }

    // Ini fungsi khusus untuk memutar suara -> tunggu -> pindah
    IEnumerator JedaPindahScene()
    {
        // 1. Cek apakah ada file suaranya?
        if (sumberSuara != null && suaraKlik != null)
        {
            // Bunyikan suara
            sumberSuara.PlayOneShot(suaraKlik);

            // TUNGGU SESUAI PANJANG AUDIO (Otomatis)
            // Jadi kalau audionya 3 detik, dia akan tunggu 3 detik.
            yield return new WaitForSeconds(suaraKlik.length);
        }
        else
        {
            // Kalau lupa pasang suara, pakai jeda default biar gak error
            yield return new WaitForSeconds(0.5f);
        }

        // 2. Setelah suara selesai 100%, baru pindah scene
        SceneManager.LoadScene(DevMode.Active ? "MainScene" : "IntroCutscene");
    }

    public void KeluarGame()
    {
        // Kita juga bisa kasih suara buat tombol keluar kalau mau
        if (sumberSuara != null && suaraKlik != null) sumberSuara.PlayOneShot(suaraKlik);
        
        Debug.Log("Game Ditutup!");
        
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }

    public void BukaSettings() => Tampilkan(panelSettings);
    public void KembaliKeMenu() => Tampilkan(panelMenu);

    void Tampilkan(GameObject halaman)
    {
        if (dimulai) return;
        if (sumberSuara != null && suaraKlik != null) sumberSuara.PlayOneShot(suaraKlik);
        foreach (var p in new[] { panelMenu, panelSettings, panelKesulitan }) p.SetActive(p == halaman);
    }
}
