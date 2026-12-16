// ==================== PauseMenu.cs ====================
using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    public GameObject pausePanel;
    public GameObject optionsPanel;

    bool paused = false;

    void Start()
    {
        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (optionsPanel != null)
            optionsPanel.SetActive(false);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            // No permitir pausar/despausar encima de un evento o pantalla de fin de partida
            if (StoryEventManager.Instance != null && StoryEventManager.Instance.IsEventRunning)
                return;

            if (EventUIManager.Instance != null && EventUIManager.Instance.IsEventOpen)
                return;

            if (!paused && Time.timeScale == 0f)
                return;

            if (paused)
            {
                // Si la pantalla de opciones está abierta, primero vuelve al menú de pausa
                if (optionsPanel != null && optionsPanel.activeSelf)
                {
                    CloseOptions();
                    return;
                }

                Resume();
            }
            else
            {
                Pause();
            }
        }
    }

    public void Pause()
    {
        paused = true;

        if (optionsPanel != null)
            optionsPanel.SetActive(false);

        if (pausePanel != null)
            pausePanel.SetActive(true);

        Time.timeScale = 0f;
        Cursor.visible = true;
    }

    public void Resume()
    {
        paused = false;

        if (optionsPanel != null)
            optionsPanel.SetActive(false);

        if (pausePanel != null)
            pausePanel.SetActive(false);

        Time.timeScale = 1f;
    }

    public void OpenOptions()
    {
        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (optionsPanel != null)
            optionsPanel.SetActive(true);
    }

    public void CloseOptions()
    {
        if (optionsPanel != null)
            optionsPanel.SetActive(false);

        if (pausePanel != null)
            pausePanel.SetActive(true);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void MainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Menu");
    }
}