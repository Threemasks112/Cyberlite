using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UISatsScripts : MonoBehaviour
{
    [Header("Health_Bar")]
    public Slider healthSlider;
    public PlayerHealth playerHealth;
    [Tooltip("Optional. Shows the health as a number, for example 75 / 100")]
    public TextMeshProUGUI healthText;
    [Tooltip("Colour of the health number while health is coming back")]
    public Color regenColor = new Color(0.36f, 1f, 0.54f);
    [Tooltip("How fast the bar slides to the new value. 0 = jumps instantly")]
    public float healthBarSpeed = 60f;

    private Color healthTextColor;
    private bool healthTextColorSaved;

    [Header("Dash_Cooldown_Bar")]
    public Slider dashSlider;
    public PlayerController playerController;

    [Header("Ammo_Counter")]
    public GunLogic gunLogic;

    [Header("Stat_Texts")]
    public TextMeshProUGUI damageText;
    public TextMeshProUGUI fireRateText;
    public TextMeshProUGUI ammoText;
    public TextMeshProUGUI critChanceText;
    public TextMeshProUGUI critDamageText;
    [Tooltip("Optional. Auto-created in the revamped Cyberlite stats panel if left empty.")]
    public TextMeshProUGUI shardText;

    [Header("Stats_Panel (shown while holding TAB)")]
    public GameObject statsPanel;
    public KeyCode showStatsKey = KeyCode.Tab;

    [Header("Cyberlite HUD & Stats Panel Layout")]
    [SerializeField] private bool applyCyberRevamp = true;
    [SerializeField] private bool hideStatIcons = true;
    [SerializeField] private bool moveHudGroupTopLeft = true;
    [SerializeField] private Vector2 hudGroupTopLeftOffset = new Vector2(20f, -18f);
    [SerializeField] private bool matchHealthBarWidth = true;
    [SerializeField] private float fallbackPanelWidth = 225f;
    [SerializeField] private float panelHeight = 292f;
    [SerializeField] private float gapBelowHudGroup = 10f;

    private static readonly Color PanelFill = new Color(0.039f, 0.055f, 0.102f, 0.92f);
    private static readonly Color HeaderFill = new Color(0.06f, 0.09f, 0.16f, 0.96f);
    private static readonly Color CyberCyan = new Color(0.094f, 0.824f, 0.941f, 1f);
    private static readonly Color CyberPink = new Color(1f, 0.18f, 0.46f, 1f);
    private static readonly Color LabelColor = new Color(0.62f, 0.76f, 0.86f, 1f);
    private static readonly Color ValueColor = new Color(0.95f, 0.98f, 1f, 1f);
    private static readonly Color RowDivider = new Color(0.094f, 0.824f, 0.941f, 0.14f);

    private readonly List<TextMeshProUGUI> _rowLabels = new List<TextMeshProUGUI>();
    private readonly List<TextMeshProUGUI> _rowValues = new List<TextMeshProUGUI>();
    private TextMeshProUGUI _perksSummaryText;
    private bool _revampBuilt;

    private static readonly string[] StatRowNames =
    {
        "DAMAGE",
        "CRIT CHANCE",
        "CRIT DAMAGE",
        "SHOT DELAY",
        "MAGAZINE",
        "RELOAD TIME",
        "BULLET SPEED",
        "ARMOR",
        "LIFE STEAL",
        "MOVE SPEED",
        "DASH COOLDOWN",
        "SHARDS"
    };

    void Start()
    {
        if (applyCyberRevamp && statsPanel != null)
        {
            BuildCyberStatsPanel();
        }
        else if (shardText == null && critDamageText != null)
        {
            TextMeshProUGUI cloned = Instantiate(critDamageText, critDamageText.transform.parent);
            cloned.name = "ShardText";
            shardText = cloned;
        }

        if (statsPanel != null) statsPanel.SetActive(false);
    }

    void Update()
    {
        if (statsPanel != null)
        {
            bool show = Input.GetKey(showStatsKey);
            if (statsPanel.activeSelf != show) statsPanel.SetActive(show);
        }

        StatsManager stats = StatsManager.Instance;
        if (stats == null) return;

        if (playerHealth == null) playerHealth = FindFirstObjectByType<PlayerHealth>();
        if (playerHealth != null) UpdateHealth();

        if (playerController == null) playerController = FindFirstObjectByType<PlayerController>();
        if (playerController != null && dashSlider != null)
        {
            bool onCooldown = playerController.DashCooldownTimer > 0;
            dashSlider.gameObject.SetActive(onCooldown);
            if (onCooldown)
            {
                dashSlider.maxValue = playerController.DashCooldown;
                dashSlider.value = playerController.DashCooldownTimer;
            }
        }

        if (gunLogic == null) gunLogic = FindFirstObjectByType<GunLogic>();

        if (ammoText != null)
        {
            ammoText.text = gunLogic != null
                ? "Ammo: " + gunLogic.CurrentAmmo + "/" + gunLogic.MagazineSize
                : "Ammo: " + stats.MagazineSize + "/" + stats.MagazineSize;
        }

        if (_revampBuilt)
        {
            UpdateCyberStatsRows(stats);
        }
        else
        {
            if (damageText != null) damageText.text = "Damage: " + stats.Damage;
            if (fireRateText != null) fireRateText.text = "Fire Rate: " + stats.FireRate.ToString("0.00");
            if (critChanceText != null) critChanceText.text = "Crit Chance: " + stats.CriticalChance + "%";
            if (critDamageText != null) critDamageText.text = "Crit Damage: x" + stats.CritDamageFactor.ToString("0.0");
            if (shardText != null && GameMaster.Instance != null)
            {
                GameMaster gm = GameMaster.Instance;
                string capTag = gm.experienceForLevelUp >= gm.maxExperienceForLevelUp ? " (MAX)" : "";
                shardText.text = $"Shards: {gm.currentXP}/{gm.experienceForLevelUp}{capTag} (Lvl {gm.playerlevel})";
            }
        }
    }

    private void UpdateCyberStatsRows(StatsManager stats)
    {
        if (_rowValues.Count < StatRowNames.Length) return;

        float moveSpeed = playerController != null ? playerController.MoveSpeed : stats.MovementSpeed;
        float dashCd = playerController != null ? playerController.DashCooldown : stats.DashCooldown;

        _rowValues[0].text = stats.Damage.ToString();
        _rowValues[1].text = stats.CriticalChance + "%";
        _rowValues[2].text = "x" + stats.CritDamageFactor.ToString("0.0");
        _rowValues[3].text = stats.FireRate.ToString("0.00") + "s";
        _rowValues[4].text = stats.MagazineSize.ToString();
        _rowValues[5].text = stats.ReloadTime.ToString("0.00") + "s";
        _rowValues[6].text = Mathf.RoundToInt(stats.BulletForce).ToString();
        _rowValues[7].text = Mathf.RoundToInt(stats.Armor).ToString();
        _rowValues[8].text = stats.LifeStealOnHit > 0 ? "+" + stats.LifeStealOnHit + " HP" : "0";
        _rowValues[9].text = moveSpeed.ToString("0.0");
        _rowValues[10].text = dashCd.ToString("0.00") + "s";

        if (GameMaster.Instance != null)
        {
            GameMaster gm = GameMaster.Instance;
            string capTag = gm.experienceForLevelUp >= gm.maxExperienceForLevelUp ? " [MAX]" : "";
            _rowValues[11].text = $"{gm.currentXP}/{gm.experienceForLevelUp}{capTag} (LVL {gm.playerlevel})";
        }
        else
        {
            _rowValues[11].text = "0/5 (LVL 1)";
        }

        if (_perksSummaryText != null)
        {
            _perksSummaryText.text = BuildActivePerksString(stats);
        }
    }

    private static string BuildActivePerksString(StatsManager stats)
    {
        List<string> active = new List<string>();
        if (stats.HasGravedigger) active.Add("GRAVEDIGGER");
        if (stats.HasExecutioner) active.Add("EXECUTIONER");
        if (stats.HasLastRound) active.Add("LAST ROUND");
        if (stats.HasGlassCannon) active.Add("GLASS CANNON");
        if (stats.HasOvercharge) active.Add("OVERCHARGE");
        if (stats.HasPhaseDash) active.Add("PHASE DASH");
        if (stats.HasKineticBattery) active.Add("KINETIC BATTERY");
        if (stats.HasSecondWind) active.Add(stats.SecondWindUsed ? "SECOND WIND (USED)" : "SECOND WIND");
        if (stats.HasCombatMedic) active.Add("COMBAT MEDIC");
        if (stats.HasAdrenalineRush) active.Add("ADRENALINE");
        if (stats.HasScavenger) active.Add("SCAVENGER");

        if (active.Count == 0) return "<color=#5A7388>NONE INSTALLED</color>";
        return string.Join("  •  ", active);
    }

    private void BuildCyberStatsPanel()
    {
        TMP_FontAsset cyberFont = damageText != null ? damageText.font : null;
        Canvas rootCanvas = GetComponentInParent<Canvas>();
        if (rootCanvas != null) rootCanvas = rootCanvas.rootCanvas;
        RectTransform canvasRect = rootCanvas != null ? rootCanvas.GetComponent<RectTransform>() : null;

        // Disable legacy child visuals & icons inside statsPanel
        for (int i = 0; i < statsPanel.transform.childCount; i++)
        {
            statsPanel.transform.GetChild(i).gameObject.SetActive(false);
        }

        if (hideStatIcons)
        {
            HideIconsNearText(damageText);
            HideIconsNearText(fireRateText);
            HideIconsNearText(critChanceText);
            HideIconsNearText(critDamageText);
        }

        // 1. Move Health, Ammo, and Dash Cooldown together as one cohesive top-left group
        float leftEdgeX = hudGroupTopLeftOffset.x;
        float bottomOfHudGroupY = -105f;
        float measuredWidth = fallbackPanelWidth;

        if (canvasRect != null && healthSlider != null)
        {
            if (moveHudGroupTopLeft)
            {
                MoveHudGroupTogetherToTopLeft(canvasRect, hudGroupTopLeftOffset);
            }

            Canvas.ForceUpdateCanvases();

            if (TryGetCombinedBoundsInCanvas(canvasRect, out float minX, out float maxX, out float minY))
            {
                leftEdgeX = minX;
                bottomOfHudGroupY = minY;
                if (matchHealthBarWidth)
                {
                    measuredWidth = Mathf.Clamp(maxX - minX, 195f, 320f);
                }
            }
        }

        // 2. Reparent statsPanel under rootCanvas and place directly below Health + Ammo + Dash Cooldown
        RectTransform panelRect = statsPanel.GetComponent<RectTransform>();
        if (panelRect != null)
        {
            if (canvasRect != null && statsPanel.transform.parent != canvasRect)
            {
                statsPanel.transform.SetParent(canvasRect, false);
                int targetSibling = Mathf.Max(0, canvasRect.childCount - 2);
                statsPanel.transform.SetSiblingIndex(targetSibling);
            }

            panelRect.anchorMin = new Vector2(0f, 1f);
            panelRect.anchorMax = new Vector2(0f, 1f);
            panelRect.pivot = new Vector2(0f, 1f);
            panelRect.localScale = Vector3.one;
            panelRect.sizeDelta = new Vector2(measuredWidth, panelHeight);
            panelRect.anchoredPosition = new Vector2(leftEdgeX, bottomOfHudGroupY - gapBelowHudGroup);
        }

        Image panelBg = statsPanel.GetComponent<Image>();
        if (panelBg == null) panelBg = statsPanel.AddComponent<Image>();
        panelBg.sprite = null;
        panelBg.color = PanelFill;
        panelBg.raycastTarget = false;

        Outline outline = statsPanel.GetComponent<Outline>();
        if (outline == null) outline = statsPanel.AddComponent<Outline>();
        outline.effectColor = CyberCyan;
        outline.effectDistance = new Vector2(1.2f, -1.2f);

        // Compact Top Header Bar
        float headerHeight = 24f;
        GameObject headerObj = new GameObject("CyberHeader", typeof(RectTransform), typeof(Image));
        headerObj.transform.SetParent(statsPanel.transform, false);
        RectTransform headerRect = headerObj.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.anchoredPosition = Vector2.zero;
        headerRect.sizeDelta = new Vector2(0f, headerHeight);

        Image headerBg = headerObj.GetComponent<Image>();
        headerBg.color = HeaderFill;
        headerBg.raycastTarget = false;

        GameObject accentLine = new GameObject("AccentLine", typeof(RectTransform), typeof(Image));
        accentLine.transform.SetParent(headerObj.transform, false);
        RectTransform lineRect = accentLine.GetComponent<RectTransform>();
        lineRect.anchorMin = new Vector2(0f, 0f);
        lineRect.anchorMax = new Vector2(1f, 0f);
        lineRect.pivot = new Vector2(0.5f, 0f);
        lineRect.anchoredPosition = Vector2.zero;
        lineRect.sizeDelta = new Vector2(0f, 1.5f);
        Image lineImg = accentLine.GetComponent<Image>();
        lineImg.color = CyberPink;
        lineImg.raycastTarget = false;

        TextMeshProUGUI headerLabel = CreateTMP("HeaderTitle", headerObj.transform, cyberFont, 10f, FontStyles.Bold, CyberCyan, TextAlignmentOptions.MidlineLeft);
        RectTransform hLabelRect = headerLabel.rectTransform;
        hLabelRect.anchorMin = Vector2.zero;
        hLabelRect.anchorMax = Vector2.one;
        hLabelRect.offsetMin = new Vector2(9f, 1f);
        hLabelRect.offsetMax = new Vector2(-9f, 0f);
        headerLabel.characterSpacing = 1.4f;
        headerLabel.text = "01  //  SHARD UPGRADES";

        // Compact 2-column rows
        _rowLabels.Clear();
        _rowValues.Clear();

        float startY = -(headerHeight + 4f);
        float rowHeight = 17.5f;

        for (int i = 0; i < StatRowNames.Length; i++)
        {
            float y = startY - i * rowHeight;

            GameObject rowObj = new GameObject("StatRow_" + i, typeof(RectTransform));
            rowObj.transform.SetParent(statsPanel.transform, false);
            RectTransform rowRect = rowObj.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0f, 1f);
            rowRect.anchorMax = new Vector2(1f, 1f);
            rowRect.pivot = new Vector2(0.5f, 1f);
            rowRect.anchoredPosition = new Vector2(0f, y);
            rowRect.sizeDelta = new Vector2(0f, rowHeight);

            GameObject divObj = new GameObject("Divider", typeof(RectTransform), typeof(Image));
            divObj.transform.SetParent(rowObj.transform, false);
            RectTransform divRect = divObj.GetComponent<RectTransform>();
            divRect.anchorMin = new Vector2(0f, 0f);
            divRect.anchorMax = new Vector2(1f, 0f);
            divRect.pivot = new Vector2(0.5f, 0f);
            divRect.offsetMin = new Vector2(9f, 0f);
            divRect.offsetMax = new Vector2(-9f, 1f);
            Image divImg = divObj.GetComponent<Image>();
            divImg.color = RowDivider;
            divImg.raycastTarget = false;

            TextMeshProUGUI lbl = CreateTMP("Label", rowObj.transform, cyberFont, 9.5f, FontStyles.Bold, LabelColor, TextAlignmentOptions.MidlineLeft);
            RectTransform lblRect = lbl.rectTransform;
            lblRect.anchorMin = Vector2.zero;
            lblRect.anchorMax = Vector2.one;
            lblRect.offsetMin = new Vector2(9f, 0f);
            lblRect.offsetMax = new Vector2(-86f, 0f);
            lbl.characterSpacing = 0.8f;
            lbl.text = StatRowNames[i];

            Color valCol = (i == StatRowNames.Length - 1) ? CyberCyan : ValueColor;
            TextMeshProUGUI val = CreateTMP("Value", rowObj.transform, cyberFont, 10f, FontStyles.Bold, valCol, TextAlignmentOptions.MidlineRight);
            RectTransform valRect = val.rectTransform;
            valRect.anchorMin = Vector2.zero;
            valRect.anchorMax = Vector2.one;
            valRect.offsetMin = new Vector2(86f, 0f);
            valRect.offsetMax = new Vector2(-9f, 0f);

            _rowLabels.Add(lbl);
            _rowValues.Add(val);
        }

        // Compact Bottom Active Perks Section
        float perksTopY = startY - StatRowNames.Length * rowHeight - 5f;

        TextMeshProUGUI perksHeader = CreateTMP("PerksHeader", statsPanel.transform, cyberFont, 9f, FontStyles.Bold, CyberPink, TextAlignmentOptions.TopLeft);
        RectTransform phRect = perksHeader.rectTransform;
        phRect.anchorMin = new Vector2(0f, 1f);
        phRect.anchorMax = new Vector2(1f, 1f);
        phRect.pivot = new Vector2(0.5f, 1f);
        phRect.anchoredPosition = new Vector2(0f, perksTopY);
        phRect.sizeDelta = new Vector2(0f, 13f);
        phRect.offsetMin = new Vector2(9f, phRect.offsetMin.y);
        phRect.offsetMax = new Vector2(-9f, phRect.offsetMax.y);
        perksHeader.characterSpacing = 1.2f;
        perksHeader.text = "INSTALLED CYBERWARE";

        _perksSummaryText = CreateTMP("PerksList", statsPanel.transform, cyberFont, 9f, FontStyles.Bold, CyberCyan, TextAlignmentOptions.TopLeft);
        RectTransform plRect = _perksSummaryText.rectTransform;
        plRect.anchorMin = new Vector2(0f, 0f);
        plRect.anchorMax = new Vector2(1f, 1f);
        plRect.offsetMin = new Vector2(9f, 7f);
        plRect.offsetMax = new Vector2(-9f, perksTopY - 14f);
        _perksSummaryText.textWrappingMode = TextWrappingModes.Normal;
        _perksSummaryText.enableAutoSizing = true;
        _perksSummaryText.fontSizeMin = 7.5f;
        _perksSummaryText.fontSizeMax = 9f;

        _revampBuilt = true;
    }

    private RectTransform FindTopLevelHudHolder(Transform leaf, RectTransform canvasRect)
    {
        if (leaf == null) return null;
        Transform current = leaf;
        Transform parent = current.parent;

        while (parent != null && parent != canvasRect)
        {
            if (parent.name == "GameUI" || parent.name == "UICanvas") break;
            current = parent;
            parent = parent.parent;
        }

        return current as RectTransform;
    }

    private void MoveHudGroupTogetherToTopLeft(RectTransform canvasRect, Vector2 targetTopLeft)
    {
        List<RectTransform> holders = new List<RectTransform>();

        void AddUniqueHolder(Component comp)
        {
            if (comp == null) return;
            RectTransform holder = FindTopLevelHudHolder(comp.transform, canvasRect);
            if (holder != null && holder.gameObject != statsPanel && !holders.Contains(holder))
            {
                holders.Add(holder);
            }
        }

        AddUniqueHolder(healthSlider);
        AddUniqueHolder(ammoText);
        AddUniqueHolder(dashSlider);

        if (holders.Count == 0) return;

        // Calculate combined bounding box of Health + Ammo + Dash Cooldown before moving
        float groupMinX = float.MaxValue;
        float groupMaxY = float.MinValue;
        for (int i = 0; i < holders.Count; i++)
        {
            Bounds b = RectTransformUtility.CalculateRelativeRectTransformBounds(canvasRect, holders[i]);
            if (b.min.x < groupMinX) groupMinX = b.min.x;
            if (b.max.y > groupMaxY) groupMaxY = b.max.y;
        }

        float canvasLeft = -canvasRect.rect.width * canvasRect.pivot.x;
        float canvasTop = canvasRect.rect.height * (1f - canvasRect.pivot.y);

        float desiredLeft = canvasLeft + targetTopLeft.x;
        float desiredTop = canvasTop + targetTopLeft.y;

        Vector3 delta = new Vector3(desiredLeft - groupMinX, desiredTop - groupMaxY, 0f);

        // Apply identical offset to all holders so Health, Ammo, and Dash stay locked in their exact original layout
        for (int i = 0; i < holders.Count; i++)
        {
            holders[i].localPosition += delta;
        }
    }

    private bool TryGetCombinedBoundsInCanvas(RectTransform canvasRect, out float minX, out float maxX, out float minY)
    {
        float localMinX = float.MaxValue;
        float localMaxX = float.MinValue;
        float localMinY = float.MaxValue;
        bool found = false;

        float canvasLeft = -canvasRect.rect.width * canvasRect.pivot.x;
        float canvasTop = canvasRect.rect.height * (1f - canvasRect.pivot.y);

        void Accumulate(Component comp)
        {
            if (comp == null) return;
            RectTransform rt = comp.GetComponent<RectTransform>();
            if (rt == null) return;
            Bounds b = RectTransformUtility.CalculateRelativeRectTransformBounds(canvasRect, rt);
            float leftFromCanvasLeft = b.min.x - canvasLeft;
            float rightFromCanvasLeft = b.max.x - canvasLeft;
            float bottomFromCanvasTop = b.min.y - canvasTop;

            if (leftFromCanvasLeft < localMinX) localMinX = leftFromCanvasLeft;
            if (rightFromCanvasLeft > localMaxX) localMaxX = rightFromCanvasLeft;
            if (bottomFromCanvasTop < localMinY) localMinY = bottomFromCanvasTop;
            found = true;
        }

        Accumulate(healthSlider);
        Accumulate(ammoText);
        Accumulate(dashSlider);

        minX = localMinX;
        maxX = localMaxX;
        minY = localMinY;
        return found;
    }

    private void HideIconsNearText(TextMeshProUGUI txt)
    {
        if (txt == null) return;
        foreach (Image img in txt.GetComponentsInChildren<Image>(true))
        {
            img.gameObject.SetActive(false);
        }

        Transform parent = txt.transform.parent;
        if (parent != null && parent.gameObject != statsPanel)
        {
            foreach (Image img in parent.GetComponentsInChildren<Image>(true))
            {
                if (img.gameObject != statsPanel)
                    img.gameObject.SetActive(false);
            }
        }
    }

    private static TextMeshProUGUI CreateTMP(string name, Transform parent, TMP_FontAsset font, float size, FontStyles style, Color color, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }

    private void UpdateHealth()
    {
        int current = Mathf.Max(0, playerHealth.currentHealth);

        if (healthSlider != null)
        {
            healthSlider.maxValue = playerHealth.maxHealth;

            healthSlider.value = healthBarSpeed > 0f
                ? Mathf.MoveTowards(healthSlider.value, current, healthBarSpeed * Time.unscaledDeltaTime)
                : current;
        }

        if (healthText == null) return;

        if (!healthTextColorSaved)
        {
            healthTextColor = healthText.color;
            healthTextColorSaved = true;
        }

        healthText.text = current + " / " + playerHealth.maxHealth;
        healthText.color = playerHealth.IsRegenerating ? regenColor : healthTextColor;
    }
}