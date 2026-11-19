using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    public GameObject PauseMenuPanel;
    public GameObject OptionsPanel;
    public GameObject ShowStatsPanel;
    public GameObject SoundsPanelPause; 
    public GameObject VideoPanelPause; 


    public string MainMenuScene = "NEW_MainMenu";

    public static bool IsPaused { get; private set; }
    
    private float timeScaleBeforePause = 1f;

    void Start()
    {
        PauseMenuPanel.SetActive(false);
        OptionsPanel.SetActive(false);
        SoundsPanelPause.SetActive(false);
        VideoPanelPause.SetActive(false);
        IsPaused = false;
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
            else if (SoundsPanelPause.activeSelf)
            {
                BacktoPauseOptionsSounds();
            }
            else if (VideoPanelPause.activeSelf)
            {
                BackToOptionsVideo();
            }
            else if (OptionsPanel.activeSelf)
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
        timeScaleBeforePause = Time.timeScale;
        Time.timeScale = 0f;
        IsPaused = true;

        PauseMenuPanel.SetActive(true);
        ShowStatsPanel.SetActive(true);
    }

    // Buttons
    public void ResumeGame()
    {
        Time.timeScale = timeScaleBeforePause;
        IsPaused = false;

        PauseMenuPanel.SetActive(false);
        ShowStatsPanel.SetActive(false); 
        OptionsPanel.SetActive(false);
    }

    public void Options()
    {
        PauseMenuPanel.SetActive(false);
        OptionsPanel.SetActive(true);
    }

    public void EndRun()
    {
        
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        IsPaused = false;

        SceneManager.LoadScene(MainMenuScene);
    }

    public void QuitGame()
    {
        Application.Quit();

        Debug.Log("Quiting Game");
    }

    // Back Buttons
    public void BackToPauseMenu()
    {
        OptionsPanel.SetActive(false);
        PauseMenuPanel.SetActive(true);
    }

    public void BacktoPauseOptionsSounds()
    {
        SoundsPanelPause.SetActive(false);
        OptionsPanel.SetActive(true);
    }

    public void BackToOptionsVideo()
    {
        VideoPanelPause.SetActive(false);
        OptionsPanel.SetActive(true);
    }


    // Go to in Options
    public void GoToSound()
    {
        OptionsPanel.SetActive(false);
        SoundsPanelPause.SetActive(true);
    }

    public void GoToVideo()
    {
        OptionsPanel.SetActive(false);
        VideoPanelPause.SetActive(true);
    }

}
