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
    private const float DashSpeedBonus = 2f;
    private const float DashDurationBonus = 0.05f;
    private const float DashCooldownReduction = 0.1f;
    private const float MinDashCooldown = 0.1f;
    private const int HealthBonus = 20;
    private const float ArmorBonus = 10f;

    public static UpgradeManager Instance;

    public UpgradeType[] currentChoices = new UpgradeType[3];

    [Header("Buttons")]
    public TextMeshProUGUI button1Text;
    public TextMeshProUGUI button2Text;
    public TextMeshProUGUI button3Text;

    [Header("Cards (filled in by the upgrade screen builder)")]
    public CyberUpgradeCard[] cards = new CyberUpgradeCard[0];

    private void Awake()
    {
        Instance  = this;
    }

    public void GenerateChoices()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        FindCardsIfMissing();

        List<UpgradeType> options = new List<UpgradeType>();
        foreach (UpgradeType upgrade in System.Enum.GetValues(typeof(UpgradeType)))
        {
            if (!IsMaxedOut(upgrade, player)) options.Add(upgrade);
        }

        // Shuffles the front of the list so the three choices are always different
        for (int i = 0; i < currentChoices.Length; i++)
        {
            int pick = Random.Range(i, options.Count);
            (options[i], options[pick]) = (options[pick], options[i]);
            currentChoices[i] = options[i];
        }

        ShowChoice(0, button1Text);
        ShowChoice(1, button2Text);
        ShowChoice(2, button3Text);
    }

    // The card list can lose its link in the scene, so the cards are found on the level up screen instead
    private void FindCardsIfMissing()
    {
        if (cards != null && cards.Length > 0 && cards[0] != null) return;

        Transform screen = GameMaster.Instance != null && GameMaster.Instance.levelUpScreen != null
            ? GameMaster.Instance.levelUpScreen.transform
            : transform;

        cards = screen.GetComponentsInChildren<CyberUpgradeCard>(true);
    }

    private bool IsMaxedOut(UpgradeType upgrade, PlayerController player)
    {
        if (upgrade == UpgradeType.ReloadTime) return StatsManager.Instance.ReloadTime <= MinReloadTime;
        if (upgrade == UpgradeType.DashCooldown) return player != null && player.DashCooldown <= MinDashCooldown;
        return false;
    }

    // Scenes without the rebuilt screen still show the upgrade's name on their plain buttons
    private void ShowChoice(int index, TextMeshProUGUI buttonText)
    {
        CyberUpgradeInfo info = Describe(currentChoices[index]);
        buttonText.text = info.Title;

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
            return Info(CyberUpgradeCategory.Offense, "DAMAGE", "+" + DamageBonus, "Every bullet hits harder.", "BULLET DAMAGE",
                stats.Damage.ToString(), (stats.Damage + DamageBonus).ToString());

        case UpgradeType.CriticalChance:
            return Info(CyberUpgradeCategory.Offense, "CRIT CHANCE", "+" + CritChanceBonus + "%", "Bullets land critical hits more often.", "CRITICAL CHANCE",
                stats.CriticalChance + "%", (stats.CriticalChance + CritChanceBonus) + "%");

        case UpgradeType.CriticalDamageMultiplyer:
            return Info(CyberUpgradeCategory.Offense, "CRIT DAMAGE", "+" + Number(CritDamageBonus, "0.0") + "X", "Critical hits deal even more damage.", "CRITICAL MULTIPLIER",
                "X" + Number(stats.CritDamageFactor, "0.0"), "X" + Number(stats.CritDamageFactor + CritDamageBonus, "0.0"));

        case UpgradeType.FireRate:
            return Info(CyberUpgradeCategory.Weapon, "FIRE RATE", "-10%", "Less time between each shot.", "SHOT DELAY",
                Number(stats.FireRate, "0.00") + "S", Number(stats.FireRate * FireRateMultiplier, "0.00") + "S");

        case UpgradeType.MagazineSize:
            return Info(CyberUpgradeCategory.Weapon, "MAGAZINE", "+" + MagazineBonus, "Carry more bullets before reloading.", "MAGAZINE SIZE",
                stats.MagazineSize.ToString(), (stats.MagazineSize + MagazineBonus).ToString());

        case UpgradeType.ReloadTime:
            return Info(CyberUpgradeCategory.Weapon, "QUICK RELOAD", "-" + Number(ReloadReduction, "0.0") + "S", "Get back into the fight sooner.", "RELOAD TIME",
                Number(stats.ReloadTime, "0.0") + "S", Number(Mathf.Max(MinReloadTime, stats.ReloadTime - ReloadReduction), "0.0") + "S");

        case UpgradeType.BulletForce:
            return Info(CyberUpgradeCategory.Weapon, "BULLET FORCE", "+" + Number(BulletForceBonus, "0"), "Bullets fly faster.", "BULLET FORCE",
                Number(stats.BulletForce, "0"), Number(stats.BulletForce + BulletForceBonus, "0"));

        case UpgradeType.MovementSpeed:
            float moveSpeed = player != null ? player.MoveSpeed : stats.MovementSpeed;
            return Info(CyberUpgradeCategory.Mobility, "MOVE SPEED", "+" + Number(MoveSpeedBonus, "0"), "Run faster, and move faster while aiming.", "RUN SPEED",
                Number(moveSpeed, "0"), Number(moveSpeed + MoveSpeedBonus, "0"));

        case UpgradeType.DashSpeed:
            float dashSpeed = player != null ? player.DashSpeed : stats.DashSpeed;
            return Info(CyberUpgradeCategory.Mobility, "DASH SPEED", "+" + Number(DashSpeedBonus, "0"), "Each dash launches you faster.", "DASH SPEED",
                Number(dashSpeed, "0"), Number(dashSpeed + DashSpeedBonus, "0"));

        case UpgradeType.DashDurastion:
            float dashDuration = player != null ? player.DashDuration : stats.DashDurastion;
            return Info(CyberUpgradeCategory.Mobility, "DASH LENGTH", "+" + Number(DashDurationBonus, "0.00") + "S", "Stay in slow motion dash for longer.", "DASH TIME",
                Number(dashDuration, "0.00") + "S", Number(dashDuration + DashDurationBonus, "0.00") + "S");

        case UpgradeType.DashCooldown:
            float dashCooldown = player != null ? player.DashCooldown : stats.DashCooldown;
            return Info(CyberUpgradeCategory.Mobility, "DASH RECHARGE", "-" + Number(DashCooldownReduction, "0.0") + "S", "Dash again sooner.", "DASH COOLDOWN",
                Number(dashCooldown, "0.0") + "S", Number(Mathf.Max(MinDashCooldown, dashCooldown - DashCooldownReduction), "0.0") + "S");

        case UpgradeType.CurrentHealth:
            int maxHealth = playerHealth != null ? playerHealth.maxHealth : stats.CurrentHealth;
            return Info(CyberUpgradeCategory.Defense, "MAX HEALTH", "+" + HealthBonus, "Raises max health and repairs the same amount.", "MAX HEALTH",
                maxHealth.ToString(), (maxHealth + HealthBonus).ToString());

        default:
            return Info(CyberUpgradeCategory.Defense, "ARMOR", "+" + Number(ArmorBonus, "0"), "Reduces the damage of every hit you take.", "ARMOR",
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
        ApplyUpgrade(currentChoices[0]);
    }


    public void PickUpgrade2()
    {
        ApplyUpgrade(currentChoices[1]);
    }


    public void PickUpgrade3()
    {
        ApplyUpgrade(currentChoices[2]);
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

        case UpgradeType.DashSpeed:
            StatsManager.Instance.DashSpeed += DashSpeedBonus;
            if (player != null) player.AddDashSpeed(DashSpeedBonus);
            break;

        case UpgradeType.DashDurastion:
            StatsManager.Instance.DashDurastion += DashDurationBonus;
            if (player != null) player.AddDashDuration(DashDurationBonus);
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
        }

        CloseUpgradeMenu();
    }


     private void CloseUpgradeMenu()
    {
        GameMaster.Instance.levelUpScreen.SetActive(false);

        Time.timeScale = 1f;
    }

}
