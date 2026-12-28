using SeventhFloor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseMenuController : MonoBehaviour
{
    [Header("UI Panels")]
    public GameObject pauseMenuUI;   
    public GameObject optionsPanel;  
    public GameObject notesPanel;
    [Tooltip("Disembunyikan selama jeda")] public CanvasGroup hud;

    [Header("Player Reference")]
    public PlayerMovement playerScript; 

    [Header("Scene Names")]
    public string mainMenuScene = "IntroCutscene"; 

    public static bool GameIsPaused = false;

    void Start()
    {
        if (pauseMenuUI != null) pauseMenuUI.SetActive(false);
        if (optionsPanel != null) optionsPanel.SetActive(false);
        if (notesPanel != null) notesPanel.SetActive(false);
        
        GameIsPaused = false;
        Time.timeScale = 1f; 
        
        // Pastikan suara nyala saat game mulai (untuk jaga-jaga)
        AudioListener.pause = false; 
    }

    void Update()
    {
        // Selama membaca catatan, Esc hanya menutup catatannya.
        if (NoteReader.IsOpen) return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (GameIsPaused)
            {
                ResumeGame();
            }
            else if (!RunSession.Current.IsOver)
            {
                PauseGame();
            }
        }
    }

    public void ResumeGame()
    {
        if (pauseMenuUI != null) pauseMenuUI.SetActive(false);
        if (optionsPanel != null) optionsPanel.SetActive(false);
        if (notesPanel != null) notesPanel.SetActive(false);

        if (hud != null) hud.alpha = 1f;
        Time.timeScale = 1f; 
        GameIsPaused = false;

        // Kunci kursor lagi
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Nyalakan player
        if (playerScript != null) playerScript.enabled = true;

        // --- UPDATE: NYALAKAN SUARA LAGI ---
        AudioListener.pause = false; 
    }

    void PauseGame()
    {
        // Selama transisi, layar hitam menutupi menu ini.
        if (GameManager.instance != null && !GameManager.instance.CanPause) return;
        if (pauseMenuUI != null) pauseMenuUI.SetActive(true);
        if (hud != null) hud.alpha = 0f;
        
        Time.timeScale = 0f; 
        GameIsPaused = true;

        // Bebaskan kursor
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Matikan player
        if (playerScript != null) playerScript.enabled = false;

        // --- UPDATE: MATIKAN SEMUA SUARA ---
        AudioListener.pause = true;
    }

    public void RestartLevel()
    {
        // Reset semua kondisi sebelum reload
        Time.timeScale = 1f; 
        GameIsPaused = false;
        AudioListener.pause = false; // PENTING: Nyalakan suara lagi sebelum restart

        RunSession.Retry();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void LoadMainMenu()
    {
        Time.timeScale = 1f;
        GameIsPaused = false;
        AudioListener.pause = false; // PENTING: Nyalakan suara lagi sebelum pindah

        SceneManager.LoadScene(mainMenuScene);
    }

    public void QuitGame()
    {
        Debug.Log("Keluar dari Game...");
        Application.Quit();
    }
    
    public void OpenOptions()
    {
        pauseMenuUI.SetActive(false); 
        optionsPanel.SetActive(true);
    }

    public void OpenNotes()
    {
        pauseMenuUI.SetActive(false);
        notesPanel.SetActive(true);
    }

    public void CloseNotes()
    {
        notesPanel.SetActive(false);
        pauseMenuUI.SetActive(true);
    }

    public void CloseOptions()
    {
        optionsPanel.SetActive(false);
        pauseMenuUI.SetActive(true);
    }
}
