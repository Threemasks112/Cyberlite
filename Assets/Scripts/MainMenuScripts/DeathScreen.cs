using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Goes on UICanvas next to PauseMenu. PlayerHealth opens the panel, and its three buttons call the public methods below.
public class DeathScreen : MonoBehaviour
{
    public string MainMenuScene = "MainMenu";

    [Tooltip("The panel to show when the player dies. Only this object gets hidden and shown")]
    [SerializeField] private GameObject deathPanel;

    [Tooltip("Optional gameplay HUD CanvasGroup to unblock while the death screen is open")]
    [SerializeField] private CanvasGroup gameHudGroup;

    [Tooltip("Selected when the screen opens, so it also works with the keyboard")]
    [SerializeField] private Button firstButton;

    [Tooltip("Seconds the panel takes to fade in. Only used when the panel has a Canvas Group")]
    [SerializeField] private float fadeInLength = 0.4f;

    private CanvasGroup panelGroup;

    private void Awake()
    {
        if (deathPanel != null) deathPanel.SetActive(false);

        if (gameHudGroup == null)
        {
            GameObject hudObj = GameObject.Find("GameUI");
            if (hudObj != null) gameHudGroup = hudObj.GetComponent<CanvasGroup>();
        }
    }

    // The game is frozen while this screen is open, so the fade runs on unscaled time
    private void Update()
    {
        if (panelGroup == null || panelGroup.alpha >= 1f) return;
        panelGroup.alpha = Mathf.MoveTowards(panelGroup.alpha, 1f, Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeInLength));
    }

    public void Show()
    {
        if (deathPanel == null)
        {
            Debug.LogWarning("DeathScreen has no Death Panel assigned, so the level restarts instead.", this);
            RestartGame();
            return;
        }

        if (gameHudGroup != null)
        {
            gameHudGroup.interactable = false;
            gameHudGroup.blocksRaycasts = false;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        panelGroup = deathPanel.GetComponent<CanvasGroup>();
        if (panelGroup != null)
        {
            panelGroup.alpha = 0f;
            panelGroup.interactable = true;
            panelGroup.blocksRaycasts = true;
        }

        deathPanel.SetActive(true);
        Time.timeScale = 0f;

        if (firstButton != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(firstButton.gameObject);
        }
    }

    // Buttons
    public void RestartGame()
    {
        LoadScene(SceneManager.GetActiveScene().name);
    }

    public void GoToMainMenu()
    {
        LoadScene(MainMenuScene);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void LoadScene(string sceneName)
    {
        if (gameHudGroup != null)
        {
            gameHudGroup.interactable = true;
            gameHudGroup.blocksRaycasts = true;
        }

        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        SceneManager.LoadScene(sceneName);
    }
}