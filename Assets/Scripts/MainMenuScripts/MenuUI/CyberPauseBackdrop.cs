using UnityEngine;

// Fades in the dark screen and run status behind the pause menu, and fades the HUD out, while the game is paused.
[RequireComponent(typeof(CanvasGroup))]
public class CyberPauseBackdrop : MonoBehaviour
{
    private const float FadeSpeed = 6f;

    [SerializeField] private GameObject[] content;
    [SerializeField] private CanvasGroup hud;

    private CanvasGroup canvasGroup;

    public void Configure(GameObject[] newContent, CanvasGroup newHud)
    {
        content = newContent;
        hud = newHud;
    }

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
        SetContentActive(false);
    }

    private void Update()
    {
        float target = PauseMenu.IsPaused ? 1f : 0f;
        if (Mathf.Approximately(canvasGroup.alpha, target)) return;

        canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, target, FadeSpeed * Time.unscaledDeltaTime);
        if (hud != null) hud.alpha = 1f - canvasGroup.alpha;
        SetContentActive(canvasGroup.alpha > 0f);
    }

    private void SetContentActive(bool active)
    {
        foreach (GameObject item in content)
        {
            if (item.activeSelf != active) item.SetActive(active);
        }
    }
}
