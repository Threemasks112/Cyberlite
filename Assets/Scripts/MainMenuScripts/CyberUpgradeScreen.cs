using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Runs the upgrade screen: keeps the game frozen, stops accidental picks, and handles keyboard selection.
[RequireComponent(typeof(Canvas), typeof(CanvasGroup))]
public class CyberUpgradeScreen : MonoBehaviour
{
    // The player is usually shooting when a level up happens, so clicks are ignored until the cards have landed
    private const float InputLockLength = 0.65f;

    [SerializeField] private Button[] cards;
    [SerializeField] private TMP_Text levelText;

    private Canvas canvas;
    private CanvasGroup canvasGroup;
    private GameObject lastSelected;
    private float openTime;

    public void Configure(Button[] newCards, TMP_Text newLevelText)
    {
        cards = newCards;
        levelText = newLevelText;
    }

    private void Awake()
    {
        canvas = GetComponent<Canvas>();
        canvasGroup = GetComponent<CanvasGroup>();
    }

    private void OnEnable()
    {
        openTime = 0f;
        lastSelected = null;
        canvas.enabled = true;
        canvasGroup.interactable = false;

        if (levelText != null && GameMaster.Instance != null)
        {
            levelText.text = GameMaster.Instance.playerlevel.ToString("00");
        }

        ClearSelection();
    }

    private void OnDisable()
    {
        ClearSelection();
    }

    private void Update()
    {
        // The pause menu can open on top of this screen, and takes over until it closes
        if (PauseMenu.IsPaused)
        {
            canvas.enabled = false;
            canvasGroup.interactable = false;
            ClearSelection();
            return;
        }

        canvas.enabled = true;
        openTime += Time.unscaledDeltaTime;
        if (openTime < InputLockLength) return;

        canvasGroup.interactable = true;
        KeepSelection();
        CheckNumberKeys();
    }

    // Dash slow motion recovers on its own timer, so the freeze is applied again after it has run
    private void LateUpdate()
    {
        Time.timeScale = 0f;
    }

    private void KeepSelection()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return;

        GameObject current = eventSystem.currentSelectedGameObject;
        if (current != null && current.activeInHierarchy && current.transform.IsChildOf(transform))
        {
            lastSelected = current;
            return;
        }

        eventSystem.SetSelectedGameObject(lastSelected != null ? lastSelected : cards[0].gameObject);
    }

    private void CheckNumberKeys()
    {
        for (int i = 0; i < cards.Length; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i))
            {
                cards[i].onClick.Invoke();
                return;
            }
        }
    }

    private void ClearSelection()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return;

        GameObject current = eventSystem.currentSelectedGameObject;
        if (current != null && current.transform.IsChildOf(transform))
        {
            eventSystem.SetSelectedGameObject(null);
        }
    }
}
