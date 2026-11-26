using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shows level info, Blackwall Layer, hostile threat scaling, and active modifier details on the pause screen.
public class CyberRunStatus : MonoBehaviour
{
    private const float RefreshInterval = 0.25f;

    [Header("Legacy Player Stat References (Automatically Hidden)")]
    [SerializeField] private TMP_Text healthValue;
    [SerializeField] private RectTransform healthFill;
    [SerializeField] private Graphic healthFillGraphic;
    [SerializeField] private Color healthyColor = Color.cyan;
    [SerializeField] private Color lowHealthColor = Color.magenta;
    [SerializeField] private TMP_Text damageValue;
    [SerializeField] private TMP_Text fireRateValue;
    [SerializeField] private TMP_Text magazineValue;
    [SerializeField] private TMP_Text critChanceValue;
    [SerializeField] private TMP_Text critDamageValue;

    private static readonly Color CyberCyan = new Color(0.094f, 0.824f, 0.941f, 1f);
    private static readonly Color CyberPink = new Color(1f, 0.18f, 0.46f, 1f);
    private static readonly Color OverclockOrange = new Color(1f, 0.55f, 0.15f, 1f);
    private static readonly Color GlassRed = new Color(1f, 0.165f, 0.427f, 1f);
    private static readonly Color SwarmPurple = new Color(0.753f, 0.341f, 1f, 1f);
    private static readonly Color ShardGreen = new Color(0.361f, 1f, 0.541f, 1f);
    private static readonly Color LabelColor = new Color(0.62f, 0.76f, 0.86f, 1f);
    private static readonly Color SubTextColor = new Color(0.84f, 0.92f, 0.98f, 1f);
    private static readonly Color BoxBg = new Color(0.045f, 0.068f, 0.125f, 0.9f);
    private static readonly Color RowDivider = new Color(0.094f, 0.824f, 0.941f, 0.15f);

    private TMP_Text _protocolValue;
    private TMP_Text _layerValue;
    private TMP_Text _sectorValue;
    private TMP_Text _enemyHpValue;
    private TMP_Text _enemyDmgValue;
    private TMP_Text _enemySpdValue;

    private Image _modifierAccentBar;
    private TMP_Text _modifierTitleText;
    private TMP_Text _modifierDescText;

    private float _nextRefresh;
    private bool _built;

    public void Configure(TMP_Text health, RectTransform fill, Graphic fillGraphic, Color healthy, Color low,
        TMP_Text damage, TMP_Text fireRate, TMP_Text magazine, TMP_Text critChance, TMP_Text critDamage)
    {
        healthValue = health;
        healthFill = fill;
        healthFillGraphic = fillGraphic;
        healthyColor = healthy;
        lowHealthColor = low;
        damageValue = damage;
        fireRateValue = fireRate;
        magazineValue = magazine;
        critChanceValue = critChance;
        critDamageValue = critDamage;

        BuildLevelReportUI();
        Refresh();
    }

    private void Awake()
    {
        BuildLevelReportUI();
    }

    private void OnEnable()
    {
        BuildLevelReportUI();
        Refresh();
    }

    private void Update()
    {
        if (Time.unscaledTime >= _nextRefresh) Refresh();
    }

    private void Refresh()
    {
        _nextRefresh = Time.unscaledTime + RefreshInterval;
        if (!_built) return;

        StatsManager stats = StatsManager.Instance;
        GameMaster gm = GameMaster.Instance;

        bool isEndless = GameModeState.IsEndlessMode;
        int layer = isEndless ? Mathf.Max(1, GameModeState.LoopCount) : 1;
        LoopModifierType mod = isEndless ? GameModeState.ActiveModifier : LoopModifierType.None;
        Color accent = GetModifierColor(mod);

        // 1. Protocol & Layer
        if (_protocolValue != null)
        {
            _protocolValue.text = isEndless ? "ENDLESS BREACH" : "STANDARD RUN";
            _protocolValue.color = isEndless ? CyberPink : CyberCyan;
        }

        if (_layerValue != null)
        {
            _layerValue.text = isEndless ? $"BLACKWALL LAYER {layer:00}" : "SURFACE SECTOR";
            _layerValue.color = accent;
        }

        // 2. Current Room / Sector & Hostile Count
        if (_sectorValue != null)
            if (_sectorValue != null)
            {
                MapGenerator map = MapGenerator.Instance;
                int depth = map != null
                    ? map.Depth
                    : (GameModeState.PendingSaveToRestore != null ? GameModeState.PendingSaveToRestore.depth : 0);

                string stageLabel;
                if (depth <= 0)
                {
                    stageLabel = "START ZONE";
                }
                else if (map != null && map.IsBossDepth(depth))
                {
                    stageLabel = "BOSS ARENA";
                }
                else
                {
                    int totalCombat = map != null ? map.RoomsBeforeBoss : 4;
                    stageLabel = $"SECTOR {depth:00}/{totalCombat:00}";
                }

                int alive = gm != null ? Mathf.Max(0, gm.enemyAlive) : 0;
                _sectorValue.text = alive > 0
                    ? $"{stageLabel}  ({alive} HOSTILES)"
                    : $"{stageLabel}  (CLEAR)";
            }

        // 3. Exact Hostile Scaling Readouts
        float hpMult = stats != null ? stats.GetEnemyHealthMultiplier() : (isEndless ? 1f + (layer - 1) * 0.40f : 1f);
        float dmgMult = stats != null ? stats.GetEnemyDamageMultiplier() : (isEndless ? 1f + (layer - 1) * 0.20f : 1f);
        float spdMult = stats != null ? stats.GetEnemySpeedMultiplier() : 1f;

        if (_enemyHpValue != null)
        {
            int hpPct = Mathf.RoundToInt(hpMult * 100f);
            int hpBonus = hpPct - 100;
            _enemyHpValue.text = hpBonus > 0 ? $"{hpPct}%  (+{hpBonus}%)" : "100%  (BASE)";
            _enemyHpValue.color = hpBonus > 0 ? CyberPink : Color.white;
        }

        if (_enemyDmgValue != null)
        {
            int dmgPct = Mathf.RoundToInt(dmgMult * 100f);
            int dmgBonus = dmgPct - 100;
            _enemyDmgValue.text = dmgBonus > 0 ? $"{dmgPct}%  (+{dmgBonus}%)" : "100%  (BASE)";
            _enemyDmgValue.color = dmgBonus > 0 ? CyberPink : Color.white;
        }

        if (_enemySpdValue != null)
        {
            int spdPct = Mathf.RoundToInt(spdMult * 100f);
            int spdBonus = spdPct - 100;
            _enemySpdValue.text = spdBonus > 0 ? $"{spdPct}%  (+{spdBonus}%)" : "100%  (BASE)";
            _enemySpdValue.color = spdBonus > 0 ? OverclockOrange : Color.white;
        }

        // 4. Modifier Explanation Card
        if (_modifierAccentBar != null) _modifierAccentBar.color = accent;

        if (_modifierTitleText != null)
        {
            _modifierTitleText.text = isEndless ? GetModifierTitle(mod) : "PROTOCOL // STANDARD DEPLOYMENT";
            _modifierTitleText.color = accent;
        }

        if (_modifierDescText != null)
        {
            _modifierDescText.text = isEndless
                ? GetModifierDescription(mod, layer)
                : "Clear each sector and defeat the Boss to complete the run. Switch to Endless Mode from the Main Menu to descend into the Blackwall Layers.";
        }
    }

    private void BuildLevelReportUI()
    {
        if (_built) return;

        TMP_FontAsset font = damageValue != null ? damageValue.font : (healthValue != null ? healthValue.font : null);

        // Hide all old Health & Player Stat rows inside this card
        for (int i = 0; i < transform.childCount; i++)
        {
            GameObject child = transform.GetChild(i).gameObject;
            // Keep decorative frame/border images on the root if any, hide content rows & old labels
            if (child.GetComponentInChildren<TMP_Text>(true) != null ||
                (healthFill != null && (child.transform == healthFill || healthFill.IsChildOf(child.transform))))
            {
                child.SetActive(false);
            }
        }

        // Container occupying the interior of the Run Status panel
        GameObject root = new GameObject("BlackwallLevelReport", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = new Vector2(18f, 18f);
        rootRect.offsetMax = new Vector2(-18f, -18f);

        float rowHeight = 28f;
        float y = 0f;

        _protocolValue = CreateInfoRow(root.transform, font, y, rowHeight, "MODE", CyberPink);
        y -= rowHeight;

        _layerValue = CreateInfoRow(root.transform, font, y, rowHeight, "DEPTH", CyberCyan);
        y -= rowHeight;

        _sectorValue = CreateInfoRow(root.transform, font, y, rowHeight, "SECTOR STATUS", Color.white);
        y -= (rowHeight + 8f);

        // Hostile Threat Scaling Subheader
        TMP_Text threatHeader = CreateTMP("ThreatHeader", root.transform, font, 11.5f, FontStyles.Bold, CyberPink, TextAlignmentOptions.MidlineLeft);
        RectTransform thRect = threatHeader.rectTransform;
        thRect.anchorMin = new Vector2(0f, 1f);
        thRect.anchorMax = new Vector2(1f, 1f);
        thRect.pivot = new Vector2(0.5f, 1f);
        thRect.anchoredPosition = new Vector2(0f, y);
        thRect.sizeDelta = new Vector2(0f, 20f);
        threatHeader.characterSpacing = 1.8f;
        threatHeader.text = "HOSTILE THREAT SCALING";
        y -= 22f;

        _enemyHpValue = CreateInfoRow(root.transform, font, y, rowHeight, "ENEMY HEALTH", Color.white);
        y -= rowHeight;

        _enemyDmgValue = CreateInfoRow(root.transform, font, y, rowHeight, "ENEMY DAMAGE", Color.white);
        y -= rowHeight;

        _enemySpdValue = CreateInfoRow(root.transform, font, y, rowHeight, "ENEMY SPEED", Color.white);
        y -= (rowHeight + 12f);

        // Bottom Modifier Explanation Box
        GameObject modBox = new GameObject("ModifierInfoBox", typeof(RectTransform), typeof(Image));
        modBox.transform.SetParent(root.transform, false);
        RectTransform boxRect = modBox.GetComponent<RectTransform>();
        boxRect.anchorMin = new Vector2(0f, 0f);
        boxRect.anchorMax = new Vector2(1f, 1f);
        boxRect.offsetMin = new Vector2(0f, 0f);
        boxRect.offsetMax = new Vector2(0f, y);

        Image boxImg = modBox.GetComponent<Image>();
        boxImg.color = BoxBg;
        boxImg.raycastTarget = false;

        Outline boxOutline = modBox.AddComponent<Outline>();
        boxOutline.effectColor = new Color(0.094f, 0.824f, 0.941f, 0.32f);
        boxOutline.effectDistance = new Vector2(1f, -1f);

        // Left vertical accent strip
        GameObject strip = new GameObject("AccentStrip", typeof(RectTransform), typeof(Image));
        strip.transform.SetParent(modBox.transform, false);
        RectTransform stripRect = strip.GetComponent<RectTransform>();
        stripRect.anchorMin = new Vector2(0f, 0f);
        stripRect.anchorMax = new Vector2(0f, 1f);
        stripRect.pivot = new Vector2(0f, 0.5f);
        stripRect.anchoredPosition = Vector2.zero;
        stripRect.sizeDelta = new Vector2(3.5f, 0f);
        _modifierAccentBar = strip.GetComponent<Image>();
        _modifierAccentBar.color = CyberCyan;
        _modifierAccentBar.raycastTarget = false;

        _modifierTitleText = CreateTMP("ModifierTitle", modBox.transform, font, 12.5f, FontStyles.Bold, CyberCyan, TextAlignmentOptions.TopLeft);
        RectTransform mtRect = _modifierTitleText.rectTransform;
        mtRect.anchorMin = new Vector2(0f, 1f);
        mtRect.anchorMax = new Vector2(1f, 1f);
        mtRect.pivot = new Vector2(0.5f, 1f);
        mtRect.anchoredPosition = new Vector2(0f, -10f);
        mtRect.sizeDelta = new Vector2(-24f, 20f);
        _modifierTitleText.characterSpacing = 1.4f;

        _modifierDescText = CreateTMP("ModifierDesc", modBox.transform, font, 12f, FontStyles.Normal, SubTextColor, TextAlignmentOptions.TopLeft);
        RectTransform mdRect = _modifierDescText.rectTransform;
        mdRect.anchorMin = new Vector2(0f, 0f);
        mdRect.anchorMax = new Vector2(1f, 1f);
        mdRect.offsetMin = new Vector2(12f, 10f);
        mdRect.offsetMax = new Vector2(-12f, -34f);
        _modifierDescText.textWrappingMode = TextWrappingModes.Normal;
        _modifierDescText.enableAutoSizing = true;
        _modifierDescText.fontSizeMin = 9.5f;
        _modifierDescText.fontSizeMax = 12f;

        _built = true;
    }

    private static TMP_Text CreateInfoRow(Transform parent, TMP_FontAsset font, float yPos, float height, string labelText, Color initialValColor)
    {
        GameObject row = new GameObject("Row_" + labelText, typeof(RectTransform));
        row.transform.SetParent(parent, false);
        RectTransform rowRect = row.GetComponent<RectTransform>();
        rowRect.anchorMin = new Vector2(0f, 1f);
        rowRect.anchorMax = new Vector2(1f, 1f);
        rowRect.pivot = new Vector2(0.5f, 1f);
        rowRect.anchoredPosition = new Vector2(0f, yPos);
        rowRect.sizeDelta = new Vector2(0f, height);

        GameObject div = new GameObject("Divider", typeof(RectTransform), typeof(Image));
        div.transform.SetParent(row.transform, false);
        RectTransform divRect = div.GetComponent<RectTransform>();
        divRect.anchorMin = new Vector2(0f, 0f);
        divRect.anchorMax = new Vector2(1f, 0f);
        divRect.pivot = new Vector2(0.5f, 0f);
        divRect.anchoredPosition = Vector2.zero;
        divRect.sizeDelta = new Vector2(0f, 1f);
        Image divImg = div.GetComponent<Image>();
        divImg.color = RowDivider;
        divImg.raycastTarget = false;

        TMP_Text lbl = CreateTMP("Label", row.transform, font, 12f, FontStyles.Bold, LabelColor, TextAlignmentOptions.MidlineLeft);
        RectTransform lblRect = lbl.rectTransform;
        lblRect.anchorMin = Vector2.zero;
        lblRect.anchorMax = Vector2.one;
        lblRect.offsetMin = new Vector2(0f, 0f);
        lblRect.offsetMax = new Vector2(-140f, 0f);
        lbl.characterSpacing = 1.2f;
        lbl.text = labelText;

        TMP_Text val = CreateTMP("Value", row.transform, font, 12.5f, FontStyles.Bold, initialValColor, TextAlignmentOptions.MidlineRight);
        RectTransform valRect = val.rectTransform;
        valRect.anchorMin = Vector2.zero;
        valRect.anchorMax = Vector2.one;
        valRect.offsetMin = new Vector2(120f, 0f);
        valRect.offsetMax = new Vector2(0f, 0f);

        return val;
    }

    private static TMP_Text CreateTMP(string name, Transform parent, TMP_FontAsset font, float size, FontStyles style, Color color, TextAlignmentOptions align)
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

    private static Color GetModifierColor(LoopModifierType mod)
    {
        switch (mod)
        {
            case LoopModifierType.OverclockedEnemies: return OverclockOrange;
            case LoopModifierType.GlassArena: return GlassRed;
            case LoopModifierType.SwarmProtocol: return SwarmPurple;
            case LoopModifierType.RichShards: return ShardGreen;
            default: return CyberCyan;
        }
    }

    private static string GetModifierTitle(LoopModifierType mod)
    {
        switch (mod)
        {
            case LoopModifierType.OverclockedEnemies: return "ANOMALY // OVERCLOCKED HOSTILES";
            case LoopModifierType.GlassArena: return "ANOMALY // GLASS ARENA";
            case LoopModifierType.SwarmProtocol: return "ANOMALY // SWARM PROTOCOL";
            case LoopModifierType.RichShards: return "ANOMALY // SHARD SURGE";
            default: return "PROTOCOL // BASELINE LAYER";
        }
    }

    private static string GetModifierDescription(LoopModifierType mod, int layer)
    {
        switch (mod)
        {
            case LoopModifierType.OverclockedEnemies:
                return "Hostile neural-links are overclocked (+20% movement & lunge speed). Eliminating enemies grants +1 bonus XP per shard.";
            case LoopModifierType.GlassArena:
                return "Blackwall firewall destabilized: all enemy attacks and all player gunfire deal +25% bonus damage.";
            case LoopModifierType.SwarmProtocol:
                return "Reinforcement relays breached: every spawner deploys +1 additional hostile unit per spawn point.";
            case LoopModifierType.RichShards:
                return "Data-cache leak detected: defeated enemies have an extra +35% chance to drop an additional XP shard.";
            default:
                return layer <= 1
                    ? "Initial breach layer. Defeat the Boss to descend deeper into the Blackwall—hostiles gain +40% HP and +20% DMG per layer."
                    : "Hostiles gain +40% HP and +20% DMG per Blackwall Layer descended.";
        }
    }
}