using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    public GameObject PauseMenuPanel;
    public GameObject OptionsPanel;
    public GameObject ShowStatsPanel;
    public GameObject SoundsPanelPause;
    public GameObject VideoPanelPause;

    public string MainMenuScene = "MainMenu";

    public static bool IsPaused { get; private set; }

    private float timeScaleBeforePause = 1f;
    private PlayerController _playerController;

    void Start()
    {
        if (PauseMenuPanel != null) PauseMenuPanel.SetActive(false);
        if (OptionsPanel != null) OptionsPanel.SetActive(false);
        if (SoundsPanelPause != null) SoundsPanelPause.SetActive(false);
        if (VideoPanelPause != null) VideoPanelPause.SetActive(false);

        IsPaused = false;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;

        _playerController = Object.FindAnyObjectByType<PlayerController>();
    }

    void OnDisable()
    {
        IsPaused = false;
        if (_playerController != null)
        {
            _playerController.SetPaused(false);
        }
    }

    void Update()
    {
        if (PlayerHealth.PlayerIsDead || VictoryScreen.IsShowing || MapGenerator.IsTransitioning) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (!IsPaused)
            {
                Pause();
            }
            else if (SoundsPanelPause != null && SoundsPanelPause.activeSelf)
            {
                BacktoPauseOptionsSounds();
            }
            else if (VideoPanelPause != null && VideoPanelPause.activeSelf)
            {
                BackToOptionsVideo();
            }
            else if (OptionsPanel != null && OptionsPanel.activeSelf)
            {
                BackToPauseMenu();
            }
            else
            {
                ResumeGame();
            }
        }
    }

    public void Pause()
    {
        if (_playerController == null)
        {
            _playerController = Object.FindAnyObjectByType<PlayerController>();
        }

        // Capture current scale (or dash slow-mo scale), clamp to > 0 so we never restore 0f by accident
        timeScaleBeforePause = Time.timeScale > 0.01f ? Time.timeScale : 1f;
        IsPaused = true;

        Time.timeScale = 0f;
        Time.fixedDeltaTime = 0.02f;

        if (_playerController != null)
        {
            _playerController.SetPaused(true);
        }

        if (PauseMenuPanel != null) PauseMenuPanel.SetActive(true);
        if (ShowStatsPanel != null) ShowStatsPanel.SetActive(true);
    }

    // Buttons
    public void ResumeGame()
    {
        IsPaused = false;

        if (PauseMenuPanel != null) PauseMenuPanel.SetActive(false);
        if (ShowStatsPanel != null) ShowStatsPanel.SetActive(false);
        if (OptionsPanel != null) OptionsPanel.SetActive(false);
        if (SoundsPanelPause != null) SoundsPanelPause.SetActive(false);
        if (VideoPanelPause != null) VideoPanelPause.SetActive(false);

        if (_playerController != null)
        {
            _playerController.SetPaused(false);
        }

        // If PlayerController isn't mid-dash-recovery, restore normal speed or the saved pre-pause scale
        if (_playerController == null || !_playerController.IsRestoringTime)
        {
            float targetScale = timeScaleBeforePause > 0.01f ? timeScaleBeforePause : 1f;
            Time.timeScale = targetScale;
            Time.fixedDeltaTime = Mathf.Max(0.0001f, 0.02f * Time.timeScale);
        }
    }

    public void Options()
    {
        if (PauseMenuPanel != null) PauseMenuPanel.SetActive(false);
        if (OptionsPanel != null) OptionsPanel.SetActive(true);
    }

    public void EndRun()
    {
        // In Endless Mode, save progress before returning to Main Menu (unless player is already dead)
        if (GameModeState.IsEndlessMode && !PlayerHealth.PlayerIsDead && MapGenerator.Instance != null)
        {
            GameModeState.SaveCurrentRun(MapGenerator.Instance.Depth, MapGenerator.Instance.Seed);
        }

        IsPaused = false;
        if (_playerController != null)
        {
            _playerController.SetPaused(false);
        }

        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;

        SceneManager.LoadScene(MainMenuScene);
    }

    public void QuitGame()
    {
        if (GameModeState.IsEndlessMode && !PlayerHealth.PlayerIsDead && MapGenerator.Instance != null)
        {
            GameModeState.SaveCurrentRun(MapGenerator.Instance.Depth, MapGenerator.Instance.Seed);
        }

        Application.Quit();
        Debug.Log("Quiting Game");
    }

    // Back Buttons
    public void BackToPauseMenu()
    {
        if (OptionsPanel != null) OptionsPanel.SetActive(false);
        if (PauseMenuPanel != null) PauseMenuPanel.SetActive(true);
    }

    public void BacktoPauseOptionsSounds()
    {
        if (SoundsPanelPause != null) SoundsPanelPause.SetActive(false);
        if (OptionsPanel != null) OptionsPanel.SetActive(true);
    }

    public void BackToOptionsVideo()
    {
        if (VideoPanelPause != null) VideoPanelPause.SetActive(false);
        if (OptionsPanel != null) OptionsPanel.SetActive(true);
    }

    // Go to in Options
    public void GoToSound()
    {
        if (OptionsPanel != null) OptionsPanel.SetActive(false);
        if (SoundsPanelPause != null) SoundsPanelPause.SetActive(true);
    }

    public void GoToVideo()
    {
        if (OptionsPanel != null) OptionsPanel.SetActive(false);
        if (VideoPanelPause != null) VideoPanelPause.SetActive(true);
    }
}