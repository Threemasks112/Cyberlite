using UnityEngine;

public class StatsManager : MonoBehaviour
{
    public static StatsManager Instance;

    [Header("Damage_Output")]
    public int Damage = 25;
    public int CriticalChance = 0;
    public float CriticalDamageMultiplyer = 1f;

    [Header("Gun_Information")]
    public int MagazineSize = 5;
    public float FireRate = 1f;
    public float ReloadTime = 1.5f;
    public float BulletForce = 500f;

    [Header("Player_Stats")]
    public int CurrentHealth = 100;
    public float MovementSpeed = 5f; 
    public float DashSpeed = 20f;
    public float DashDurastion = 0.2f;
    public float DashCooldown = 1f;
    public float Armor = 0;
    public int LifeStealOnHit = 0;

    [Header("Perks")]
    public bool HasGravedigger = false;
    public int GravediggerHealPerKill = 10;

    public bool HasExecutioner = false;
    [Range(0.05f, 0.9f)] public float ExecutionerThreshold = 0.30f;
    public float ExecutionerBonusMultiplier = 1.5f;

    public bool HasLastRound = false;
    public float LastRoundDamageMultiplier = 1.35f;

    public bool HasGlassCannon = false;

    public bool HasOvercharge = false;
    public int OverchargeEveryNShots = 4;
    public float OverchargeDamageMultiplier = 1.75f;

    public bool HasPhaseDash = false;
    public int PhaseDashAmmoRefill = 2;

    public bool HasKineticBattery = false;
    public float KineticBatteryCooldownRefund = 0.5f;

    public bool HasSecondWind = false;
    public bool SecondWindUsed = false;
    [Range(0.05f, 1f)] public float SecondWindHealPercent = 0.30f;

    public bool HasCombatMedic = false;
    public float CombatMedicDelayMultiplier = 0.5f;
    [Range(0f, 1f)] public float CombatMedicInCombatRate = 0.4f;

    public bool HasAdrenalineRush = false;
    [Range(0.05f, 0.9f)] public float AdrenalineHealthThreshold = 0.35f;
    public float AdrenalineFireRateMultiplier = 0.75f;
    public float AdrenalineMoveSpeedMultiplier = 1.2f;
    public int AdrenalineCritBonus = 15;

    public bool HasScavenger = false;
    [Range(0f, 1f)] public float ScavengerExtraShardChance = 0.35f;

    [Header("Endless Mode Loop Scaling")]
    [Tooltip("Extra health multiplier added per loop after Loop 1 (0.4 = +40% HP per loop).")]
    public float loopHealthScalePerLoop = 0.40f;
    [Tooltip("Extra damage multiplier added per loop after Loop 1 (0.2 = +20% DMG per loop).")]
    public float loopDamageScalePerLoop = 0.20f;

    [Header("Enemy Stats")]
    public int EnemyHealth = 100;
    public int EnemyDamage = 25;
    public int EnemyArmor = 0;

    [Header("Boss Stats")]
    public int BossHealth = 4000;
    public int BossDamage = 40;
    public int BossArmor = 20;

    private float startingBulletForce;
    private PlayerHealth _cachedPlayerHealth;
    private PlayerController _cachedPlayerController;

    public float CritDamageFactor => 1f + CriticalDamageMultiplyer;
    public float BulletSpeedMultiplier => BulletForce / startingBulletForce;

    public bool IsAdrenalineActive
    {
        get
        {
            if (!HasAdrenalineRush) return false;
            PlayerHealth ph = GetPlayerHealth();
            if (ph == null || ph.IsDead || ph.maxHealth <= 0) return false;
            return (float)ph.currentHealth / ph.maxHealth <= AdrenalineHealthThreshold;
        }
    }

    private void Awake()
    {
        Instance = this;
        startingBulletForce = Mathf.Max(1f, BulletForce);
    }

    public float GetEnemyHealthMultiplier()
    {
        if (!GameModeState.IsEndlessMode || GameModeState.LoopCount <= 1) return 1f;
        return 1f + (GameModeState.LoopCount - 1) * loopHealthScalePerLoop;
    }

    public float GetEnemyDamageMultiplier()
    {
        if (!GameModeState.IsEndlessMode) return 1f;

        float mult = GameModeState.LoopCount > 1
            ? 1f + (GameModeState.LoopCount - 1) * loopDamageScalePerLoop
            : 1f;

        if (GameModeState.ActiveModifier == LoopModifierType.GlassArena)
        {
            mult *= 1.25f;
        }

        return mult;
    }

    public float GetEnemySpeedMultiplier()
    {
        if (GameModeState.IsEndlessMode && GameModeState.ActiveModifier == LoopModifierType.OverclockedEnemies)
        {
            return 1.20f;
        }
        return 1f;
    }

    public int RollBulletDamage(bool forceCrit = false, float extraMultiplier = 1f)
    {
        int effectiveCrit = CriticalChance + (IsAdrenalineActive ? AdrenalineCritBonus : 0);
        bool isCritical = forceCrit || Random.Range(0f, 100f) < effectiveCrit;

        float modifierMult = (GameModeState.IsEndlessMode && GameModeState.ActiveModifier == LoopModifierType.GlassArena)
            ? 1.25f
            : 1f;

        float dmg = Damage * extraMultiplier * modifierMult;
        if (isCritical)
        {
            dmg *= CritDamageFactor;
        }

        return Mathf.Max(1, Mathf.RoundToInt(dmg));
    }

    public void TriggerOnShotHit()
    {
        if (LifeStealOnHit <= 0) return;
        HealPlayer(LifeStealOnHit);
    }

    public void TriggerOnEnemyKilled()
    {
        if (HasGravedigger && GravediggerHealPerKill > 0)
        {
            HealPlayer(GravediggerHealPerKill);
        }

        if (HasKineticBattery && KineticBatteryCooldownRefund > 0f)
        {
            PlayerController pc = GetPlayerController();
            if (pc != null)
            {
                pc.ReduceActiveDashCooldown(KineticBatteryCooldownRefund);
            }
        }
    }

    private void HealPlayer(int amount)
    {
        PlayerHealth ph = GetPlayerHealth();
        if (ph != null)
        {
            ph.Heal(amount);
        }
    }

    private PlayerHealth GetPlayerHealth()
    {
        if (_cachedPlayerHealth == null)
        {
            _cachedPlayerHealth = FindFirstObjectByType<PlayerHealth>();
        }
        return _cachedPlayerHealth;
    }

    private PlayerController GetPlayerController()
    {
        if (_cachedPlayerController == null)
        {
            _cachedPlayerController = FindFirstObjectByType<PlayerController>();
        }
        return _cachedPlayerController;
    }
}