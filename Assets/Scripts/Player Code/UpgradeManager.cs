using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using TMPro;

public class UpgradeManager : MonoBehaviour
{
    private const int DamageBonus = 5;
    private const int CritChanceBonus = 5;
    private const float CritDamageBonus = 0.5f;
    private const float FireRateMultiplier = 0.9f;
    private const int MagazineBonus = 2;
    private const float ReloadReduction = 0.2f;
    private const float MinReloadTime = 0.2f;
    private const float BulletForceBonus = 100f;
    private const float MoveSpeedBonus = 1f;
    private const float DashCooldownReduction = 0.1f;
    private const float MinDashCooldown = 0.1f;
    private const int HealthBonus = 20;
    private const float ArmorBonus = 10f;
    private const int LifeStealBonus = 2;

    public static UpgradeManager Instance;

    [Header("Perk Roll Settings")]
    [Tooltip("Chance (0 to 1) on level up to get a dedicated Perk draft instead of standard stat upgrades.")]
    [Range(0f, 1f)] public float perkOfferChance = 0.25f;

    public UpgradeType[] currentChoices = new UpgradeType[3];
    private int activeChoiceCount = 3;

    [Header("Buttons")]
    public TextMeshProUGUI button1Text;
    public TextMeshProUGUI button2Text;
    public TextMeshProUGUI button3Text;

    [Header("Cards (filled in by the upgrade screen builder)")]
    public CyberUpgradeCard[] cards = new CyberUpgradeCard[0];

    private void Awake()
    {
        Instance = this;
    }

    public void GenerateChoices()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        FindCardsIfMissing();

        List<UpgradeType> availablePerks = new List<UpgradeType>();
        List<UpgradeType> availableStats = new List<UpgradeType>();

        foreach (UpgradeType upgrade in System.Enum.GetValues(typeof(UpgradeType)))
        {
            if (IsMaxedOut(upgrade, player)) continue;

            if (IsPerk(upgrade))
                availablePerks.Add(upgrade);
            else
                availableStats.Add(upgrade);
        }

        // Roll once: if we hit perkOfferChance and at least 1 perk is left, offer ONLY perks (3, 2, or 1).
        // Otherwise offer 3 standard stat upgrades.
        bool rollPerkDraft = availablePerks.Count > 0 && Random.value < perkOfferChance;
        List<UpgradeType> pool = rollPerkDraft ? availablePerks : availableStats;

        activeChoiceCount = Mathf.Min(currentChoices.Length, pool.Count);
        for (int i = 0; i < activeChoiceCount; i++)
        {
            int pick = Random.Range(i, pool.Count);
            (pool[i], pool[pick]) = (pool[pick], pool[i]);
            currentChoices[i] = pool[i];
        }

        ShowChoice(0, button1Text);
        ShowChoice(1, button2Text);
        ShowChoice(2, button3Text);
    }

    private void FindCardsIfMissing()
    {
        if (cards != null && cards.Length > 0 && cards[0] != null) return;

        Transform screen = GameMaster.Instance != null && GameMaster.Instance.levelUpScreen != null
            ? GameMaster.Instance.levelUpScreen.transform
            : transform;

        cards = screen.GetComponentsInChildren<CyberUpgradeCard>(true);
    }

    private static bool IsPerk(UpgradeType upgrade)
    {
        switch (upgrade)
        {
            case UpgradeType.Gravedigger:
            case UpgradeType.Executioner:
            case UpgradeType.LastRound:
            case UpgradeType.GlassCannon:
            case UpgradeType.Overcharge:
            case UpgradeType.PhaseDash:
            case UpgradeType.KineticBattery:
            case UpgradeType.SecondWind:
            case UpgradeType.CombatMedic:
            case UpgradeType.AdrenalineRush:
            case UpgradeType.Scavenger:
                return true;
            default:
                return false;
        }
    }

    private bool IsMaxedOut(UpgradeType upgrade, PlayerController player)
    {
        StatsManager stats = StatsManager.Instance;
        if (upgrade == UpgradeType.ReloadTime) return stats.ReloadTime <= MinReloadTime;
        if (upgrade == UpgradeType.DashCooldown) return player != null && player.DashCooldown <= MinDashCooldown;

        if (upgrade == UpgradeType.Gravedigger) return stats.HasGravedigger;
        if (upgrade == UpgradeType.Executioner) return stats.HasExecutioner;
        if (upgrade == UpgradeType.LastRound) return stats.HasLastRound;
        if (upgrade == UpgradeType.GlassCannon) return stats.HasGlassCannon;
        if (upgrade == UpgradeType.Overcharge) return stats.HasOvercharge;
        if (upgrade == UpgradeType.PhaseDash) return stats.HasPhaseDash;
        if (upgrade == UpgradeType.KineticBattery) return stats.HasKineticBattery;
        if (upgrade == UpgradeType.SecondWind) return stats.HasSecondWind;
        if (upgrade == UpgradeType.CombatMedic) return stats.HasCombatMedic;
        if (upgrade == UpgradeType.AdrenalineRush) return stats.HasAdrenalineRush;
        if (upgrade == UpgradeType.Scavenger) return stats.HasScavenger;

        return false;
    }

    private void ShowChoice(int index, TextMeshProUGUI buttonText)
    {
        if (index >= activeChoiceCount)
        {
            if (buttonText != null) buttonText.transform.parent.gameObject.SetActive(false);
            if (index < cards.Length && cards[index] != null) cards[index].HideSlot();
            return;
        }

        CyberUpgradeInfo info = Describe(currentChoices[index]);
        if (buttonText != null)
        {
            buttonText.transform.parent.gameObject.SetActive(true);
            buttonText.text = info.Title;
        }

        if (index < cards.Length && cards[index] != null) cards[index].Show(info);
    }

    private CyberUpgradeInfo Describe(UpgradeType upgrade)
    {
        StatsManager stats = StatsManager.Instance;
        PlayerController player = FindFirstObjectByType<PlayerController>();
        PlayerHealth playerHealth = FindFirstObjectByType<PlayerHealth>();

        switch (upgrade)
        {
            case UpgradeType.Damage:
                return Info(CyberUpgradeCategory.Offense, "DAMAGE", "+" + DamageBonus, "Increase bullet damage.", "BULLET DAMAGE",
                    stats.Damage.ToString(), (stats.Damage + DamageBonus).ToString());

            case UpgradeType.CriticalChance:
                return Info(CyberUpgradeCategory.Offense, "CRIT CHANCE", "+" + CritChanceBonus + "%", "Increase critical hit chance.", "CRIT CHANCE",
                    stats.CriticalChance + "%", (stats.CriticalChance + CritChanceBonus) + "%");

            case UpgradeType.CriticalDamageMultiplyer:
                return Info(CyberUpgradeCategory.Offense, "CRIT DAMAGE", "+" + Number(CritDamageBonus, "0.0") + "X", "Multiply critical hit damage.", "CRIT MULTIPLIER",
                    "X" + Number(stats.CritDamageFactor, "0.0"), "X" + Number(stats.CritDamageFactor + CritDamageBonus, "0.0"));

            case UpgradeType.FireRate:
                return Info(CyberUpgradeCategory.Weapon, "FIRE RATE", "-10%", "Shoot faster.", "SHOT DELAY",
                    Number(stats.FireRate, "0.00") + "S", Number(stats.FireRate * FireRateMultiplier, "0.00") + "S");

            case UpgradeType.MagazineSize:
                return Info(CyberUpgradeCategory.Weapon, "MAGAZINE", "+" + MagazineBonus, "Carry more bullets per mag.", "MAG SIZE",
                    stats.MagazineSize.ToString(), (stats.MagazineSize + MagazineBonus).ToString());

            case UpgradeType.ReloadTime:
                return Info(CyberUpgradeCategory.Weapon, "QUICK RELOAD", "-" + Number(ReloadReduction, "0.0") + "S", "Reload faster.", "RELOAD TIME",
                    Number(stats.ReloadTime, "0.0") + "S", Number(Mathf.Max(MinReloadTime, stats.ReloadTime - ReloadReduction), "0.0") + "S");

            case UpgradeType.BulletForce:
                return Info(CyberUpgradeCategory.Weapon, "BULLET FORCE", "+" + Number(BulletForceBonus, "0"), "Bullets travel faster.", "BULLET SPEED",
                    Number(stats.BulletForce, "0"), Number(stats.BulletForce + BulletForceBonus, "0"));

            case UpgradeType.MovementSpeed:
                float moveSpeed = player != null ? player.MoveSpeed : stats.MovementSpeed;
                return Info(CyberUpgradeCategory.Mobility, "MOVE SPEED", "+" + Number(MoveSpeedBonus, "0"), "Run and strafe faster.", "RUN SPEED",
                    Number(moveSpeed, "0"), Number(moveSpeed + MoveSpeedBonus, "0"));

            case UpgradeType.DashCooldown:
                float dashCooldown = player != null ? player.DashCooldown : stats.DashCooldown;
                return Info(CyberUpgradeCategory.Mobility, "DASH RECHARGE", "-" + Number(DashCooldownReduction, "0.0") + "S", "Lower dash cooldown.", "DASH CD",
                    Number(dashCooldown, "0.0") + "S", Number(Mathf.Max(MinDashCooldown, dashCooldown - DashCooldownReduction), "0.0") + "S");

            case UpgradeType.CurrentHealth:
                int maxHealth = playerHealth != null ? playerHealth.maxHealth : stats.CurrentHealth;
                return Info(CyberUpgradeCategory.Defense, "MAX HEALTH", "+" + HealthBonus, "Raise max HP and heal.", "MAX HEALTH",
                    maxHealth.ToString(), (maxHealth + HealthBonus).ToString());

            case UpgradeType.LifeSteal:
                return Info(CyberUpgradeCategory.Defense, "LIFE STEAL", "+" + LifeStealBonus + " HP", "Heal on every bullet hit.", "HEAL / HIT",
                    stats.LifeStealOnHit + " HP", (stats.LifeStealOnHit + LifeStealBonus) + " HP");

            // --- PERKS (Compact Effect Badges) ---
            case UpgradeType.Gravedigger:
                return Info(CyberUpgradeCategory.Perk, "GRAVEDIGGER", "+" + stats.GravediggerHealPerKill + " HP", "Restore HP on every kill.", "ON KILL",
                    "OFFLINE", "+" + stats.GravediggerHealPerKill + " HP");

            case UpgradeType.Executioner:
                return Info(CyberUpgradeCategory.Perk, "EXECUTIONER", "+50%", "Deal +50% DMG to foes under 30% HP.", "EXECUTE",
                    "OFFLINE", "+50% DMG");

            case UpgradeType.LastRound:
                return Info(CyberUpgradeCategory.Perk, "LAST ROUND", "CRIT+", "Final bullet is 100% crit +35% DMG.", "FINAL SHOT",
                    "OFFLINE", "100% CRIT");

            case UpgradeType.GlassCannon:
                return Info(CyberUpgradeCategory.Perk, "GLASS CANNON", "X2 DMG", "Double bullet DMG, halve max HP.", "TRADE-OFF",
                    "1X / 100%", "2X / 50%");

            case UpgradeType.Overcharge:
                return Info(CyberUpgradeCategory.Perk, "OVERCHARGE", "+75%", "Every 4th shot deals +75% DMG.", "4TH SHOT",
                    "OFFLINE", "+75% DMG");

            case UpgradeType.PhaseDash:
                return Info(CyberUpgradeCategory.Perk, "PHASE DASH", "+" + stats.PhaseDashAmmoRefill + " AMMO", "Dashing refills " + stats.PhaseDashAmmoRefill + " bullets.", "ON DASH",
                    "OFFLINE", "+" + stats.PhaseDashAmmoRefill + " ROUNDS");

            case UpgradeType.KineticBattery:
                return Info(CyberUpgradeCategory.Perk, "KINETIC BATTERY", "-" + Number(stats.KineticBatteryCooldownRefund, "0.0") + "S", "Kills refund 0.5s dash cooldown.", "ON KILL",
                    "OFFLINE", "-" + Number(stats.KineticBatteryCooldownRefund, "0.0") + "S CD");

            case UpgradeType.SecondWind:
                return Info(CyberUpgradeCategory.Perk, "SECOND WIND", "REVIVE", "Once per run, survive lethal hit at 30% HP.", "FAILSAFE",
                    "OFFLINE", "1 CHARGE");

            case UpgradeType.CombatMedic:
                return Info(CyberUpgradeCategory.Perk, "COMBAT MEDIC", "2X REGEN", "Halve regen delay and heal in combat.", "BIO-REGEN",
                    "OFFLINE", "ACTIVE");

            case UpgradeType.AdrenalineRush:
                return Info(CyberUpgradeCategory.Perk, "ADRENALINE", "SURGE", "Below 35% HP: +25% ROF, +20% SPD, +15% CRIT.", "LOW HP",
                    "OFFLINE", "+ROF/SPD");

            case UpgradeType.Scavenger:
                return Info(CyberUpgradeCategory.Perk, "SCAVENGER", "+35% XP", "35% chance for bonus XP shard on kill.", "LOOT DROP",
                    "OFFLINE", "+35% SHARD");

            default:
                return Info(CyberUpgradeCategory.Defense, "ARMOR", "+" + Number(ArmorBonus, "0"), "Reduce incoming damage.", "ARMOR",
                    Number(stats.Armor, "0"), Number(stats.Armor + ArmorBonus, "0"));
        }
    }

    private static CyberUpgradeInfo Info(CyberUpgradeCategory category, string title, string effect, string description, string statName, string current, string next)
    {
        return new CyberUpgradeInfo
        {
            Category = category,
            Title = title,
            Effect = effect,
            Description = description,
            StatName = statName,
            Current = current,
            Next = next
        };
    }

    private static string Number(float value, string format)
    {
        return value.ToString(format, CultureInfo.InvariantCulture);
    }

    public void PickUpgrade1()
    {
        if (activeChoiceCount > 0) ApplyUpgrade(currentChoices[0]);
    }

    public void PickUpgrade2()
    {
        if (activeChoiceCount > 1) ApplyUpgrade(currentChoices[1]);
    }

    public void PickUpgrade3()
    {
        if (activeChoiceCount > 2) ApplyUpgrade(currentChoices[2]);
    }

    private void ApplyUpgrade(UpgradeType upgrade)
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        PlayerHealth playerHealth = FindFirstObjectByType<PlayerHealth>();

        switch (upgrade)
        {
            case UpgradeType.Damage:
                StatsManager.Instance.Damage += DamageBonus;
                break;

            case UpgradeType.CriticalChance:
                StatsManager.Instance.CriticalChance += CritChanceBonus;
                break;

            case UpgradeType.CriticalDamageMultiplyer:
                StatsManager.Instance.CriticalDamageMultiplyer += CritDamageBonus;
                break;

            case UpgradeType.FireRate:
                StatsManager.Instance.FireRate *= FireRateMultiplier;
                break;

            case UpgradeType.MagazineSize:
                StatsManager.Instance.MagazineSize += MagazineBonus;
                break;

            case UpgradeType.ReloadTime:
                StatsManager.Instance.ReloadTime = Mathf.Max(MinReloadTime, StatsManager.Instance.ReloadTime - ReloadReduction);
                break;

            case UpgradeType.MovementSpeed:
                StatsManager.Instance.MovementSpeed += MoveSpeedBonus;
                if (player != null) player.AddMoveSpeed(MoveSpeedBonus);
                break;

            case UpgradeType.DashCooldown:
                StatsManager.Instance.DashCooldown = Mathf.Max(MinDashCooldown, StatsManager.Instance.DashCooldown - DashCooldownReduction);
                if (player != null) player.ReduceDashCooldown(DashCooldownReduction);
                break;

            case UpgradeType.CurrentHealth:
                StatsManager.Instance.CurrentHealth += HealthBonus;
                if (playerHealth != null) playerHealth.AddMaxHealth(HealthBonus);
                break;

            case UpgradeType.BulletForce:
                StatsManager.Instance.BulletForce += BulletForceBonus;
                break;

            case UpgradeType.Armor:
                StatsManager.Instance.Armor += ArmorBonus;
                break;

            case UpgradeType.LifeSteal:
                StatsManager.Instance.LifeStealOnHit += LifeStealBonus;
                break;

            case UpgradeType.Gravedigger:
                StatsManager.Instance.HasGravedigger = true;
                break;

            case UpgradeType.Executioner:
                StatsManager.Instance.HasExecutioner = true;
                break;

            case UpgradeType.LastRound:
                StatsManager.Instance.HasLastRound = true;
                break;

            case UpgradeType.GlassCannon:
                StatsManager.Instance.HasGlassCannon = true;
                StatsManager.Instance.Damage *= 2;
                if (playerHealth != null) playerHealth.HalveMaxHealth();
                break;

            case UpgradeType.Overcharge:
                StatsManager.Instance.HasOvercharge = true;
                break;

            case UpgradeType.PhaseDash:
                StatsManager.Instance.HasPhaseDash = true;
                break;

            case UpgradeType.KineticBattery:
                StatsManager.Instance.HasKineticBattery = true;
                break;

            case UpgradeType.SecondWind:
                StatsManager.Instance.HasSecondWind = true;
                break;

            case UpgradeType.CombatMedic:
                StatsManager.Instance.HasCombatMedic = true;
                break;

            case UpgradeType.AdrenalineRush:
                StatsManager.Instance.HasAdrenalineRush = true;
                break;

            case UpgradeType.Scavenger:
                StatsManager.Instance.HasScavenger = true;
                break;
        }

        CloseUpgradeMenu();
    }

    private void CloseUpgradeMenu()
    {
        if (GameMaster.Instance != null && GameMaster.Instance.levelUpScreen != null)
            GameMaster.Instance.levelUpScreen.SetActive(false);

        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;

        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null)
            player.SetPaused(false);
    }
}