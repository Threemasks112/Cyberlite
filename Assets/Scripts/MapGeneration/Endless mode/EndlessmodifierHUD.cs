using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Displays a temporary cyber toast banner when entering a new Endless Mode loop,
/// and optionally while holding Tab to inspect stats, fading out automatically during combat.
/// </summary>
public class EndlessModifierHUD : MonoBehaviour
{
    [Header("Optional Manual References (Auto-created if empty)")]
    [SerializeField] private TMP_Text headerText;
    [SerializeField] private TMP_Text detailText;
    [SerializeField] private Image accentBar;
    [SerializeField] private CanvasGroup hudBadgeGroup;

    [Header("Layout (Top-Center Anchor)")]
    [SerializeField] private Vector2 anchoredOffset = new Vector2(0f, -18f);
    [SerializeField] private Vector2 badgeSize = new Vector2(420f, 54f);

    [Header("Visibility & Toast Timing")]
    [SerializeField] private float displayDuration = 3.5f;
    [SerializeField] private float fadeDuration = 0.45f;
    [SerializeField] private bool showOnLoopStart = true;
    [SerializeField] private bool showWhileHoldingTab = true;

    private int _lastLoopShown = -1;
    private LoopModifierType _lastModifierShown = LoopModifierType.None;
    private float _visibleTimer;
    private float _currentAlpha;
    private RectTransform _badgeRect;

    private static readonly Color Loop1Cyan = new Color(0.133f, 0.902f, 1f);
    private static readonly Color OverclockOrange = new Color(1f, 0.55f, 0.15f);
    private static readonly Color GlassRed = new Color(1f, 0.165f, 0.427f);
    private static readonly Color SwarmPurple = new Color(0.753f, 0.341f, 1f);
    private static readonly Color ShardGreen = new Color(0.361f, 1f, 0.541f);
    private static readonly Color PanelBg = new Color(0.035f, 0.05f, 0.09f, 0.85f);

    private void Awake()
    {
        if (hudBadgeGroup == null || headerText == null || detailText == null)
        {
            BuildDefaultHudBadge();
        }
        else
        {
            _badgeRect = hudBadgeGroup.GetComponent<RectTransform>();
        }

        _currentAlpha = 0f;
        if (hudBadgeGroup != null)
        {
            hudBadgeGroup.alpha = 0f;
            hudBadgeGroup.gameObject.SetActive(false);
        }
    }

    private void Start()
    {
        RefreshDisplay(triggerToast: GameModeState.IsEndlessMode && showOnLoopStart);
    }

    private void Update()
    {
        if (!GameModeState.IsEndlessMode)
        {
            if (hudBadgeGroup != null && hudBadgeGroup.gameObject.activeSelf)
            {
                _currentAlpha = 0f;
                hudBadgeGroup.alpha = 0f;
                hudBadgeGroup.gameObject.SetActive(false);
            }
            return;
        }

        if (_lastLoopShown != GameModeState.LoopCount || _lastModifierShown != GameModeState.ActiveModifier)
        {
            RefreshDisplay(triggerToast: showOnLoopStart);
        }

        bool hideForOverlay = VictoryScreen.IsShowing || PauseMenu.IsPaused || PlayerHealth.PlayerIsDead ||
                              (GameMaster.Instance != null && GameMaster.Instance.levelUpScreen != null && GameMaster.Instance.levelUpScreen.activeSelf);

        if (hideForOverlay)
        {
            _currentAlpha = 0f;
            if (hudBadgeGroup != null)
            {
                hudBadgeGroup.alpha = 0f;
                hudBadgeGroup.gameObject.SetActive(false);
            }
            return;
        }

        bool holdingTab = showWhileHoldingTab && Keyboard.current != null && Keyboard.current.tabKey.isPressed;

        if (_visibleTimer > 0f)
        {
            _visibleTimer -= Time.unscaledDeltaTime;
        }

        float targetAlpha = (_visibleTimer > 0f || holdingTab) ? 1f : 0f;
        float fadeSpeed = fadeDuration > 0.01f ? (1f / fadeDuration) : 20f;
        _currentAlpha = Mathf.MoveTowards(_currentAlpha, targetAlpha, fadeSpeed * Time.unscaledDeltaTime);

        if (hudBadgeGroup != null)
        {
            bool shouldBeActive = _currentAlpha > 0.001f;
            if (hudBadgeGroup.gameObject.activeSelf != shouldBeActive)
            {
                hudBadgeGroup.gameObject.SetActive(shouldBeActive);
            }

            hudBadgeGroup.alpha = _currentAlpha;
        }

        if (_badgeRect != null)
        {
            // Subtle vertical slide during fade in/out
            float slideOffset = (1f - _currentAlpha) * 12f;
            _badgeRect.anchoredPosition = anchoredOffset + new Vector2(0f, slideOffset);
        }
    }

    public void TriggerBanner()
    {
        if (!GameModeState.IsEndlessMode) return;
        _visibleTimer = displayDuration;
    }

    private void RefreshDisplay(bool triggerToast)
    {
        _lastLoopShown = GameModeState.LoopCount;
        _lastModifierShown = GameModeState.ActiveModifier;

        if (!GameModeState.IsEndlessMode)
        {
            if (hudBadgeGroup != null) hudBadgeGroup.gameObject.SetActive(false);
            return;
        }

        Color accent = GetModifierColor(GameModeState.ActiveModifier);
        string title = GetModifierShortTitle(GameModeState.ActiveModifier);
        string effect = GetModifierShortEffect(GameModeState.ActiveModifier);

        if (headerText != null)
        {
            headerText.text = $"ENDLESS  //  LOOP {GameModeState.LoopCount:00}";
            headerText.color = accent;
        }

        if (detailText != null)
        {
            detailText.text = $"{title}  •  {effect}";
        }

        if (accentBar != null)
        {
            accentBar.color = accent;
        }

        if (triggerToast)
        {
            _visibleTimer = displayDuration;
        }
    }

    private void BuildDefaultHudBadge()
    {
        GameObject badgeObj = new GameObject("EndlessModifierHUD", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        badgeObj.transform.SetParent(transform, false);

        _badgeRect = badgeObj.GetComponent<RectTransform>();
        _badgeRect.anchorMin = new Vector2(0.5f, 1f);
        _badgeRect.anchorMax = new Vector2(0.5f, 1f);
        _badgeRect.pivot = new Vector2(0.5f, 1f);
        _badgeRect.anchoredPosition = anchoredOffset;
        _badgeRect.sizeDelta = badgeSize;

        hudBadgeGroup = badgeObj.GetComponent<CanvasGroup>();
        hudBadgeGroup.interactable = false;
        hudBadgeGroup.blocksRaycasts = false;

        Image bg = badgeObj.GetComponent<Image>();
        bg.color = PanelBg;
        bg.raycastTarget = false;

        GameObject barObj = new GameObject("AccentBar", typeof(RectTransform), typeof(Image));
        barObj.transform.SetParent(badgeObj.transform, false);
        RectTransform barRect = barObj.GetComponent<RectTransform>();
        barRect.anchorMin = new Vector2(0f, 1f);
        barRect.anchorMax = new Vector2(1f, 1f);
        barRect.pivot = new Vector2(0.5f, 1f);
        barRect.anchoredPosition = Vector2.zero;
        barRect.sizeDelta = new Vector2(0f, 3f);

        accentBar = barObj.GetComponent<Image>();
        accentBar.color = Loop1Cyan;
        accentBar.raycastTarget = false;

        GameObject headerObj = new GameObject("LoopHeader", typeof(RectTransform), typeof(TextMeshProUGUI));
        headerObj.transform.SetParent(badgeObj.transform, false);
        RectTransform headerRect = headerObj.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 0.5f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.offsetMin = new Vector2(12f, 0f);
        headerRect.offsetMax = new Vector2(-12f, -4f);

        headerText = headerObj.GetComponent<TextMeshProUGUI>();
        headerText.alignment = TextAlignmentOptions.Center;
        headerText.fontSize = 14f;
        headerText.fontStyle = FontStyles.Bold;
        headerText.characterSpacing = 3f;
        headerText.raycastTarget = false;

        GameObject detailObj = new GameObject("ModifierDetail", typeof(RectTransform), typeof(TextMeshProUGUI));
        detailObj.transform.SetParent(badgeObj.transform, false);
        RectTransform detailRect = detailObj.GetComponent<RectTransform>();
        detailRect.anchorMin = new Vector2(0f, 0f);
        detailRect.anchorMax = new Vector2(1f, 0.52f);
        detailRect.offsetMin = new Vector2(12f, 4f);
        detailRect.offsetMax = new Vector2(-12f, 0f);

        detailText = detailObj.GetComponent<TextMeshProUGUI>();
        detailText.alignment = TextAlignmentOptions.Center;
        detailText.fontSize = 15f;
        detailText.fontStyle = FontStyles.Bold;
        detailText.color = new Color(0.92f, 0.97f, 1f, 1f);
        detailText.enableAutoSizing = true;
        detailText.fontSizeMin = 11f;
        detailText.fontSizeMax = 15f;
        detailText.raycastTarget = false;
    }

    private static Color GetModifierColor(LoopModifierType mod)
    {
        switch (mod)
        {
            case LoopModifierType.OverclockedEnemies: return OverclockOrange;
            case LoopModifierType.GlassArena: return GlassRed;
            case LoopModifierType.SwarmProtocol: return SwarmPurple;
            case LoopModifierType.RichShards: return ShardGreen;
            default: return Loop1Cyan;
        }
    }

    private static string GetModifierShortTitle(LoopModifierType mod)
    {
        switch (mod)
        {
            case LoopModifierType.OverclockedEnemies: return "OVERCLOCKED HOSTILES";
            case LoopModifierType.GlassArena: return "GLASS ARENA";
            case LoopModifierType.SwarmProtocol: return "SWARM PROTOCOL";
            case LoopModifierType.RichShards: return "SHARD SURGE";
            default: return "BASE PROTOCOL";
        }
    }

    private static string GetModifierShortEffect(LoopModifierType mod)
    {
        switch (mod)
        {
            case LoopModifierType.OverclockedEnemies: return "+20% ENEMY SPD & +1 XP";
            case LoopModifierType.GlassArena: return "+25% ALL DAMAGE";
            case LoopModifierType.SwarmProtocol: return "+1 ENEMY PER SPAWN";
            case LoopModifierType.RichShards: return "+35% XP SHARD DROP";
            default: return "STANDARD THREAT";
        }
    }
}