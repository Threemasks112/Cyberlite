using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Slides a panel in when it opens, and makes sure keyboard/gamepad players always have something selected.
[RequireComponent(typeof(CanvasGroup))]
public class CyberMenuPanel : MonoBehaviour
{
    private const float RevealLength = 0.24f;
    private const float RevealDistance = 36f;

    [SerializeField] private Selectable firstSelected;

    private CanvasGroup canvasGroup;
    private RectTransform rectTransform;
    private Vector2 restPosition;
    private GameObject lastSelected;
    private float revealTime;

    public void Configure(Selectable first)
    {
        firstSelected = first;
    }

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        rectTransform = (RectTransform)transform;
        restPosition = rectTransform.anchoredPosition;
    }

    private void OnEnable()
    {
        lastSelected = null;
        revealTime = 0f;
        ApplyReveal();
    }

    private void OnDisable()
    {
        canvasGroup.alpha = 1f;
        rectTransform.anchoredPosition = restPosition;
    }

    private void Update()
    {
        if (revealTime < RevealLength)
        {
            revealTime += Time.unscaledDeltaTime;
            ApplyReveal();
        }

        KeepSelection();
    }

    private void ApplyReveal()
    {
        float t = Mathf.Clamp01(revealTime / RevealLength);
        float eased = 1f - (1f - t) * (1f - t) * (1f - t);

        canvasGroup.alpha = eased;
        rectTransform.anchoredPosition = restPosition + new Vector2((1f - eased) * -RevealDistance, 0f);
    }

    private void KeepSelection()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return;

        GameObject current = eventSystem.currentSelectedGameObject;

        if (current != null && current.activeInHierarchy)
        {
            if (current.transform.IsChildOf(transform)) lastSelected = current;
            return;
        }

        // Nothing selected, for example after clicking empty space: restore the last choice
        if (lastSelected != null && lastSelected.activeInHierarchy)
        {
            eventSystem.SetSelectedGameObject(lastSelected);
        }
        else if (firstSelected != null)
        {
            eventSystem.SetSelectedGameObject(firstSelected.gameObject);
        }
    }
}
