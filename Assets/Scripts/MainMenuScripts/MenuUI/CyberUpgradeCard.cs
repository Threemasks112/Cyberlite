using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum CyberUpgradeCategory
{
    Offense,
    Weapon,
    Mobility,
    Defense,
    Perk
}

// Everything one card needs to show for an upgrade.
public struct CyberUpgradeInfo
{
    public CyberUpgradeCategory Category;
    public string Title;
    public string Effect;
    public string Description;
    public string StatName;
    public string Current;
    public string Next;
}

// The generated pieces of a card, filled in by the upgrade screen builder.
[System.Serializable]
public class CyberUpgradeCardParts
{
    public TMP_Text category;
    public TMP_Text effect;
    public TMP_Text title;
    public TMP_Text description;
    public TMP_Text statName;
    public TMP_Text statValue;
    public TMP_Text installText;
    public Graphic topBar;
    public Graphic outline;
    public Graphic activeOutline;
    public Graphic installFill;
}

// One choice on the upgrade screen. Rises and lights up while selected, with the mouse or the keyboard.
[RequireComponent(typeof(Button), typeof(CanvasGroup))]
public class CyberUpgradeCard : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
{
    private const float AnimationSpeed = 9f;
    private const float SelectedLift = 14f;
    private const float RevealLength = 0.3f;
    private const float RevealDistance = 56f;
    private const float RestOutlineAlpha = 0.45f;

    private static readonly Color OffenseColor = new Color(1f, 0.165f, 0.427f);
    private static readonly Color WeaponColor = new Color(0.133f, 0.902f, 1f);
    private static readonly Color MobilityColor = new Color(0.361f, 1f, 0.541f);
    private static readonly Color DefenseColor = new Color(1f, 0.722f, 0.227f);
    private static readonly Color PerkColor = new Color(0.753f, 0.341f, 1f);
    private static readonly Color BrightText = new Color(0.902f, 0.984f, 1f);
    private static readonly Color DarkText = new Color(0.027f, 0.039f, 0.071f);

    [SerializeField] private CyberUpgradeCardParts parts;
    [SerializeField] private float revealDelay;

    private Button button;
    private CanvasGroup canvasGroup;
    private RectTransform rectTransform;
    private Vector2 restPosition;
    private bool hasRestPosition;
    private Color accent = WeaponColor;
    private bool isSelected;
    private float amount;
    private float revealTime;

    public void Configure(CyberUpgradeCardParts newParts, float newRevealDelay)
    {
        parts = newParts;
        revealDelay = newRevealDelay;
    }

    public void Show(CyberUpgradeInfo info)
    {
        gameObject.SetActive(true);
        accent = ColorFor(info.Category);
        string accentHex = ColorUtility.ToHtmlStringRGB(accent);

        parts.category.text = info.Category.ToString().ToUpperInvariant();
        parts.category.color = accent;

        parts.effect.enableAutoSizing = true;
        parts.effect.fontSizeMin = 24f;
        parts.effect.fontSizeMax = 54f;
        parts.effect.textWrappingMode = TextWrappingModes.NoWrap;
        parts.effect.text = info.Effect;
        parts.effect.color = accent;

        parts.title.text = info.Title;
        parts.description.text = info.Description;
        parts.statName.text = info.StatName;

        parts.statValue.enableAutoSizing = true;
        parts.statValue.fontSizeMin = 14f;
        parts.statValue.fontSizeMax = 22f;
        parts.statValue.textWrappingMode = TextWrappingModes.NoWrap;
        parts.statValue.text = info.Current + "  >  <color=#" + accentHex + ">" + info.Next + "</color>";

        parts.topBar.color = accent;
        parts.installFill.color = accent;

        Color restOutline = accent;
        restOutline.a = RestOutlineAlpha;
        parts.outline.color = restOutline;

        Apply();
    }

    public void HideSlot()
    {
        gameObject.SetActive(false);
    }

    private static Color ColorFor(CyberUpgradeCategory category)
    {
        switch (category)
        {
            case CyberUpgradeCategory.Offense: return OffenseColor;
            case CyberUpgradeCategory.Mobility: return MobilityColor;
            case CyberUpgradeCategory.Defense: return DefenseColor;
            case CyberUpgradeCategory.Perk: return PerkColor;
            default: return WeaponColor;
        }
    }

    private void Awake()
    {
        button = GetComponent<Button>();
        canvasGroup = GetComponent<CanvasGroup>();
        rectTransform = (RectTransform)transform;
        if (!hasRestPosition)
        {
            restPosition = rectTransform.anchoredPosition;
            hasRestPosition = true;
        }
    }

    private void OnEnable()
    {
        if (rectTransform == null) rectTransform = (RectTransform)transform;
        if (!hasRestPosition)
        {
            restPosition = rectTransform.anchoredPosition;
            hasRestPosition = true;
        }

        isSelected = false;
        amount = 0f;
        revealTime = 0f;
        Apply();
    }

    private void OnDisable()
    {
        if (rectTransform != null && hasRestPosition)
            rectTransform.anchoredPosition = restPosition;
        if (canvasGroup != null)
            canvasGroup.alpha = 1f;
    }

    private void Update()
    {
        revealTime += Time.unscaledDeltaTime;
        amount = Mathf.MoveTowards(amount, isSelected ? 1f : 0f, AnimationSpeed * Time.unscaledDeltaTime);
        Apply();
    }

    private void Apply()
    {
        if (rectTransform == null || canvasGroup == null) return;

        float selected = 1f - (1f - amount) * (1f - amount);
        float t = Mathf.Clamp01((revealTime - revealDelay) / RevealLength);
        float reveal = 1f - (1f - t) * (1f - t) * (1f - t);

        canvasGroup.alpha = reveal;
        rectTransform.anchoredPosition = restPosition + new Vector2(0f, SelectedLift * selected - RevealDistance * (1f - reveal));

        Color active = accent;
        active.a = selected;
        parts.activeOutline.color = active;

        parts.installFill.rectTransform.anchorMax = new Vector2(selected, 1f);
        parts.installText.color = Color.Lerp(BrightText, DarkText, selected);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button != null && button.IsInteractable()) button.Select();
    }

    public void OnSelect(BaseEventData eventData)
    {
        isSelected = true;
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isSelected = false;
    }
}