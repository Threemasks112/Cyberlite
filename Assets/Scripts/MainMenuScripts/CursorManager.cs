using UnityEngine;
using UnityEngine.SceneManagement;

// Hides the mouse cursor during gameplay and shows it again whenever a menu needs clicking.
// Creates itself when the game starts, so it does not need to be added to any scene.
public class CursorManager : MonoBehaviour
{
    private PlayerController player;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateOnStart()
    {
        GameObject manager = new GameObject("CursorManager");
        manager.AddComponent<CursorManager>();
        DontDestroyOnLoad(manager);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
        FindPlayer();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        ShowCursor(true);
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        FindPlayer();
    }

    private void FindPlayer()
    {
        player = FindFirstObjectByType<PlayerController>();
    }

    // Applied every frame, because alt-tabbing or clicking back into the window can reset the cursor
    private void LateUpdate()
    {
        ShowCursor(player == null || IsMenuOpen());
    }

    private static bool IsMenuOpen()
    {
        if (PauseMenu.IsPaused) return true;
        if (PlayerHealth.PlayerIsDead) return true; // the death screen follows
        if (VictoryScreen.IsShowing) return true;

        GameMaster gameMaster = GameMaster.Instance;
        return gameMaster != null && gameMaster.levelUpScreen != null && gameMaster.levelUpScreen.activeInHierarchy;
    }

    private static void ShowCursor(bool show)
    {
        Cursor.visible = show;

        // Confined instead of Locked: aiming follows the mouse position, and Locked would pin it to the screen centre
        Cursor.lockState = show ? CursorLockMode.None : CursorLockMode.Confined;
    }
}
