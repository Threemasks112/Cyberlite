using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Highlight for a menu button. Mouse hover selects the button, so mouse and keyboard/gamepad share one highlight.
[RequireComponent(typeof(Button))]
public class CyberMenuButton : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
{
    private const float AnimationSpeed = 9f;
    private const float LabelShift = 10f;

    [SerializeField] private RectTransform fill;
    [SerializeField] private TMP_Text label;
    [SerializeField] private TMP_Text indexLabel;
    [SerializeField] private Color restColor = Color.white;
    [SerializeField] private Color activeColor = Color.black;
    [SerializeField] private Color indexColor = Color.cyan;

    private Button button;
    private Vector2 labelStart;
    private bool isActive;
    private float amount;

    public void Configure(RectTransform newFill, TMP_Text newLabel, TMP_Text newIndex, Color rest, Color active, Color index)
    {
        fill = newFill;
        label = newLabel;
        indexLabel = newIndex;
        restColor = rest;
        activeColor = active;
        indexColor = index;
    }

    private void Awake()
    {
        button = GetComponent<Button>();
        labelStart = label.rectTransform.anchoredPosition;
    }

    private void OnEnable()
    {
        EventSystem eventSystem = EventSystem.current;
        isActive = eventSystem != null && eventSystem.currentSelectedGameObject == gameObject;
        amount = isActive ? 1f : 0f;
        Apply();
    }

    private void OnDisable()
    {
        isActive = false;
        amount = 0f;
        Apply();
    }

    private void Update()
    {
        float target = isActive ? 1f : 0f;
        if (Mathf.Approximately(amount, target)) return;

        amount = Mathf.MoveTowards(amount, target, AnimationSpeed * Time.unscaledDeltaTime);
        Apply();
    }

    private void Apply()
    {
        float eased = 1f - (1f - amount) * (1f - amount);

        fill.anchorMax = new Vector2(eased, 1f);
        label.rectTransform.anchoredPosition = labelStart + new Vector2(LabelShift * eased, 0f);
        label.color = Color.Lerp(restColor, activeColor, eased);

        if (indexLabel != null) indexLabel.color = Color.Lerp(indexColor, activeColor, eased);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button.IsInteractable()) button.Select();
    }

    public void OnSelect(BaseEventData eventData)
    {
        isActive = true;
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isActive = false;
    }
}
