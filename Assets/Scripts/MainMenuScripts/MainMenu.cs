using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public GameObject OptionsPanel;
    public GameObject MainMenuPanel;
    public GameObject SoundsPanel;
    public GameObject ResolutionPanel;
    public GameObject ControlsPanel;

    
    
    // Main Menu Cotrolls
    public void StartGame()
    {
        SceneManager.LoadScene("EnemySceneAI");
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

    public void BackToMainMenu()
    {
        SoundsPanel.SetActive(false);
        OptionsPanel.SetActive(false);
        ResolutionPanel.SetActive(false);
        MainMenuPanel.SetActive(true);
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
        OptionsPanel.SetActive(false);
        ControlsPanel.SetActive(true);
    }
    
    
    //BackOptions

    public void BackToOptions()
    {
        SoundsPanel.SetActive(false);
        ResolutionPanel.SetActive(false);
        ControlsPanel.SetActive(false);
        OptionsPanel.SetActive(true);
    }

    
}
