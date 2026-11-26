using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Goes on UICanvas next to DeathScreen. Opens when the final boss dies in Standard Mode.
public class VictoryScreen : MonoBehaviour
{
    public string MainMenuScene = "MainMenu";

    [Tooltip("The panel to show when the boss is beaten. Only this object gets hidden and shown")]
    [SerializeField] private GameObject victoryPanel;

    [Tooltip("Optional gameplay HUD CanvasGroup to unblock while the victory screen is open")]
    [SerializeField] private CanvasGroup gameHudGroup;

    [Tooltip("Selected when the screen opens, so it also works with the keyboard")]
    [SerializeField] private Button firstButton;

    [Tooltip("Seconds to wait after the boss dies, so its death animation can play first")]
    [SerializeField] private float showDelay = 3f;

    [Tooltip("Seconds the panel takes to fade in. Only used when the panel has a Canvas Group")]
    [SerializeField] private float fadeInLength = 0.6f;

    // Lets the pause menu stay closed while this screen is up
    public static bool IsShowing { get; private set; }

    private CanvasGroup panelGroup;
    private PlayerController _playerController;

    public void Configure(GameObject panel, Button first)
    {
        victoryPanel = panel;
        firstButton = first;
    }

    private void Awake()
    {
        IsShowing = false;
        if (victoryPanel != null) victoryPanel.SetActive(false);

        if (gameHudGroup == null)
        {
            GameObject hudObj = GameObject.Find("GameUI");
            if (hudObj != null) gameHudGroup = hudObj.GetComponent<CanvasGroup>();
        }

        _playerController = FindFirstObjectByType<PlayerController>();
    }

    private void OnEnable()
    {
        BossAI.BossDefeated += HandleBossDefeated;
    }

    private void OnDisable()
    {
        BossAI.BossDefeated -= HandleBossDefeated;
        IsShowing = false;
        if (_playerController != null)
        {
            _playerController.SetInputLocked(false);
        }
    }

    private void HandleBossDefeated()
    {
        // In Endless Mode, defeating the boss advances to the next loop instead of ending the run
        if (GameModeState.IsEndlessMode) return;

        StartCoroutine(ShowAfterDelay());
    }

    private IEnumerator ShowAfterDelay()
    {
        yield return new WaitForSecondsRealtime(showDelay);

        // Dying to a last hit during the delay still counts as a death
        if (PlayerHealth.PlayerIsDead || GameModeState.IsEndlessMode) yield break;

        Show();
    }

    public void Show()
    {
        if (GameModeState.IsEndlessMode) return;

        if (victoryPanel == null)
        {
            Debug.LogWarning("VictoryScreen has no Victory Panel assigned. Run Tools > Cyberlite > Build Cyber Victory Screen.", this);
            return;
        }

        // Closes the pause menu or level up screen if one of them happens to be open
        PauseMenu pauseMenu = FindFirstObjectByType<PauseMenu>();
        if (pauseMenu != null && PauseMenu.IsPaused) pauseMenu.ResumeGame();
        if (GameMaster.Instance != null && GameMaster.Instance.levelUpScreen != null) GameMaster.Instance.levelUpScreen.SetActive(false);

        if (_playerController == null)
        {
            _playerController = FindFirstObjectByType<PlayerController>();
        }
        if (_playerController != null)
        {
            _playerController.SetInputLocked(true);
        }

        if (gameHudGroup != null)
        {
            gameHudGroup.interactable = false;
            gameHudGroup.blocksRaycasts = false;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        IsShowing = true;
        panelGroup = victoryPanel.GetComponent<CanvasGroup>();
        if (panelGroup != null)
        {
            panelGroup.alpha = 0f;
            panelGroup.interactable = true;
            panelGroup.blocksRaycasts = true;
        }

        victoryPanel.SetActive(true);
        Time.timeScale = 0f;

        if (firstButton != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(firstButton.gameObject);
        }
    }

    // The game is frozen while this screen is open, so the fade runs on unscaled time
    private void Update()
    {
        if (panelGroup == null || panelGroup.alpha >= 1f) return;
        panelGroup.alpha = Mathf.MoveTowards(panelGroup.alpha, 1f, Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeInLength));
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
        IsShowing = false;
        if (_playerController != null)
        {
            _playerController.SetInputLocked(false);
        }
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

        IsShowing = false;
        if (_playerController != null)
        {
            _playerController.SetInputLocked(false);
        }
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        SceneManager.LoadScene(sceneName);
    }
}