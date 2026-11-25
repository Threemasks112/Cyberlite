using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    public GameObject OptionsPanel;
    public GameObject MainMenuPanel;
    public GameObject SoundsPanel;
    public GameObject ResolutionPanel;
    public GameObject ControlsPanel;
    public GameObject CreditsPanel;

    [Header("Optional Endless & Continue Buttons")]
    [Tooltip("Optional: if assigned, automatically enables/disables based on whether a saved Endless run exists.")]
    public Button ContinueRunButton;

    [Tooltip("The game scene Start Game loads. Must match a scene in File > Build Profiles exactly")]
    public string GameScene = "Game_Update_Pause_UI";

    private void Start()
    {
        RefreshContinueButton();
    }

    private void OnEnable()
    {
        RefreshContinueButton();
    }

    public void RefreshContinueButton()
    {
        if (ContinueRunButton != null)
        {
            ContinueRunButton.interactable = GameModeState.HasSavedRun;
        }
    }

    // Standard Run (Original 1-loop run ending at the Boss)
    public void StartMap()
    {
        GameModeState.StartStandardRun();
        Time.timeScale = 1f;
        SceneManager.LoadScene(GameScene);
    }

    // New Endless Run (Loops infinitely after Boss with scaling & modifiers)
    public void StartEndlessMode()
    {
        GameModeState.StartNewEndlessRun();
        Time.timeScale = 1f;
        SceneManager.LoadScene(GameScene);
    }

    // Continue Saved Endless Run
    public void ContinueSavedRun()
    {
        if (!GameModeState.LoadSavedEndlessRun())
        {
            Debug.LogWarning("MainMenu: No saved Endless run found.");
            RefreshContinueButton();
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(GameScene);
    }

    public void OpenOptions()
    {
        OptionsPanel.SetActive(true);
        MainMenuPanel.SetActive(false);
    }

    public void QuitGame()
    {
        Application.Quit();
        Debug.Log("Quiting Game");
    }

    public void OpenCredits()
    {
        MainMenuPanel.SetActive(false);
        CreditsPanel.SetActive(true);
    }

    //OptionsPanel
    public void CloseOptions()
    {
        OptionsPanel.SetActive(false);
        MainMenuPanel.SetActive(true);
    }

    public void OpenSounds()
    {
        OptionsPanel.SetActive(false);
        SoundsPanel.SetActive(true);
    }

    public void OpenResolution()
    {
        OptionsPanel.SetActive(false);
        ResolutionPanel.SetActive(true);
    }

    public void OpenControls()
    {
        MainMenuPanel.SetActive(false);
        ControlsPanel.SetActive(true);
    }

    //BackOptionsButtons
    public void BackToOptionsSounds()
    {
        SoundsPanel.SetActive(false);
        OptionsPanel.SetActive(true);
    }

    public void BackToOptionsResolutions()
    {
        OptionsPanel.SetActive(true);
        ResolutionPanel.SetActive(false);
    }

    public void BackToOptionsControls()
    {
        MainMenuPanel.SetActive(true);
        ControlsPanel.SetActive(false);
    }

    // Back to main Menu
    public void BackToMainMenuOptions()
    {
        OptionsPanel.SetActive(false);
        MainMenuPanel.SetActive(true);
    }

    public void BackToMainMenuSounds()
    {
        SoundsPanel.SetActive(false);
        MainMenuPanel.SetActive(true);
    }

    public void BackToMainMenuResolution()
    {
        ResolutionPanel.SetActive(false);
        MainMenuPanel.SetActive(true);
    }

    public void BackToMainMenuControls()
    {
        ControlsPanel.SetActive(false);
        MainMenuPanel.SetActive(true);
    }

    public void BackToMainMenuCredits()
    {
        CreditsPanel.SetActive(false);
        MainMenuPanel.SetActive(true);
    }
}