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
    [Tooltip("Hanya tampil jika ada simpanan")] public GameObject tombolLanjutkan;
    [Tooltip("Tidak ada di build expo")] public GameObject tombolDeveloper;
    public GameObject tandaDeveloper;
    [Tooltip("Pemberitahuan bahwa simpanan lama akan hilang")] public GameObject tandaSimpanan;

    bool developer, dimulai;

    void Start()
    {
        DevMode.End();
        tombolDeveloper.SetActive(DevMode.Available);
        tombolLanjutkan.SetActive(SaveGame.Exists);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    /// <summary>Meneruskan simpanan: percobaan terakhir diulang dari lift.</summary>
    public void Lanjutkan()
    {
        if (dimulai) return;
        if (!SaveGame.Load())
        {
            // Simpanannya rusak, jadi tombolnya tidak ada gunanya lagi.
            SaveGame.Delete();
            tombolLanjutkan.SetActive(false);
            return;
        }
        dimulai = true;
        StartCoroutine(JedaPindahScene(RunSession.StoryDone ? "EndingScene" : "MainScene"));
    }

    // Tombol MULAI: pilih kesulitan dulu.
    public void MainkanGame() => BukaKesulitan(false);

    /// <summary>Langsung bermain tanpa cutscene, dengan panel F1.</summary>
    public void ModeDeveloper() => BukaKesulitan(true);

    void BukaKesulitan(bool untukDeveloper)
    {
        developer = untukDeveloper;
        tandaDeveloper.SetActive(developer);
        tandaSimpanan.SetActive(!developer && SaveGame.Exists);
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
        StartCoroutine(JedaPindahScene(DevMode.Active ? "MainScene" : "IntroCutscene"));
    }

    // Ini fungsi khusus untuk memutar suara -> tunggu -> pindah
    IEnumerator JedaPindahScene(string tujuan)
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
        SceneManager.LoadScene(tujuan);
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
