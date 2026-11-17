using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public GameObject OptionsPanel;
    public GameObject MainMenuPanel;
    public GameObject SoundsPanel;
    public GameObject ResolutionPanel;
    public GameObject ControlsPanel;
    public GameObject CreditsPanel;



    // Main Menu Cotrolls
    public void StartMap()
    {
        SceneManager.LoadScene("MAPDEMO 1");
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
