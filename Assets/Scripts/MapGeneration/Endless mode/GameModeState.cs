using System;
using UnityEngine;

public enum LoopModifierType
{
    None,
    OverclockedEnemies, // Enemies move +20% faster, XP shards grant +1 bonus XP
    GlassArena,         // Player and enemies both deal +25% damage
    SwarmProtocol,      // +1 extra enemy per spawn point
    RichShards          // Enemies have +35% extra XP shard drop chance
}

[Serializable]
public class EndlessRunSaveData
{
    public bool isEndlessMode;
    public int loopCount;
    public int depth;
    public int seed;
    public LoopModifierType activeModifier;

    // Player progression
    public int playerLevel;
    public int currentXP;
    public int experienceForLevelUp;
    public int maxHealth;
    public int currentHealth;

    // Stats
    public int damage;
    public int criticalChance;
    public float criticalDamageMultiplyer;
    public int magazineSize;
    public float fireRate;
    public float reloadTime;
    public float bulletForce;
    public float movementSpeed;
    public float dashCooldown;
    public float armor;
    public int lifeStealOnHit;

    // Unlocked Perks
    public bool hasGravedigger;
    public bool hasExecutioner;
    public bool hasLastRound;
    public bool hasGlassCannon;
    public bool hasOvercharge;
    public bool hasPhaseDash;
    public bool hasKineticBattery;
    public bool hasSecondWind;
    public bool secondWindUsed;
    public bool hasCombatMedic;
    public bool hasAdrenalineRush;
    public bool hasScavenger;
}

public static class GameModeState
{
    private const string SaveKey = "Cyberlite_EndlessSave_v1";
    private const string BestLoopKey = "Cyberlite_BestLoop_v1";

    public static bool IsEndlessMode { get; private set; }
    public static int LoopCount { get; private set; } = 1;
    public static LoopModifierType ActiveModifier { get; private set; } = LoopModifierType.None;
    public static EndlessRunSaveData PendingSaveToRestore { get; private set; }

    public static bool HasSavedRun => PlayerPrefs.HasKey(SaveKey) && !string.IsNullOrEmpty(PlayerPrefs.GetString(SaveKey, ""));
    public static int BestLoopReached => PlayerPrefs.GetInt(BestLoopKey, 1);

    public static void StartStandardRun()
    {
        IsEndlessMode = false;
        LoopCount = 1;
        ActiveModifier = LoopModifierType.None;
        PendingSaveToRestore = null;
    }

    public static void StartNewEndlessRun()
    {
        ClearSave();
        IsEndlessMode = true;
        LoopCount = 1;
        ActiveModifier = LoopModifierType.None;
        PendingSaveToRestore = null;
    }

    public static bool LoadSavedEndlessRun()
    {
        if (!HasSavedRun) return false;

        try
        {
            string json = PlayerPrefs.GetString(SaveKey, "");
            EndlessRunSaveData data = JsonUtility.FromJson<EndlessRunSaveData>(json);
            if (data == null || !data.isEndlessMode) return false;

            IsEndlessMode = true;
            LoopCount = Mathf.Max(1, data.loopCount);
            ActiveModifier = data.activeModifier;
            PendingSaveToRestore = data;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"GameModeState: failed to load saved run ({e.Message}).");
            ClearSave();
            return false;
        }
    }

    public static void ConsumePendingSave()
    {
        PendingSaveToRestore = null;
    }

    public static void AdvanceToNextLoop(System.Random rng)
    {
        LoopCount++;
        if (LoopCount > BestLoopReached)
        {
            PlayerPrefs.SetInt(BestLoopKey, LoopCount);
            PlayerPrefs.Save();
        }

        // Roll a new Loop Modifier for Loop 2+
        LoopModifierType[] modifiers =
        {
            LoopModifierType.OverclockedEnemies,
            LoopModifierType.GlassArena,
            LoopModifierType.SwarmProtocol,
            LoopModifierType.RichShards
        };

        int pick = rng != null ? rng.Next(0, modifiers.Length) : UnityEngine.Random.Range(0, modifiers.Length);
        ActiveModifier = modifiers[pick];
        Debug.Log($"Endless Mode: Advanced to Loop {LoopCount} | Modifier: {GetModifierDisplayName(ActiveModifier)}");
    }

    public static void SaveCurrentRun(int depth, int seed)
    {
        if (!IsEndlessMode || PlayerHealth.PlayerIsDead) return;

        StatsManager stats = StatsManager.Instance;
        GameMaster gm = GameMaster.Instance;
        PlayerHealth ph = UnityEngine.Object.FindFirstObjectByType<PlayerHealth>();
        PlayerController pc = UnityEngine.Object.FindFirstObjectByType<PlayerController>();

        if (stats == null || gm == null || ph == null) return;

        EndlessRunSaveData data = new EndlessRunSaveData
        {
            isEndlessMode = true,
            loopCount = LoopCount,
            depth = depth,
            seed = seed,
            activeModifier = ActiveModifier,

            playerLevel = gm.playerlevel,
            currentXP = gm.currentXP,
            experienceForLevelUp = gm.experienceForLevelUp,
            maxHealth = ph.maxHealth,
            currentHealth = Mathf.Clamp(ph.currentHealth, 1, ph.maxHealth),

            damage = stats.Damage,
            criticalChance = stats.CriticalChance,
            criticalDamageMultiplyer = stats.CriticalDamageMultiplyer,
            magazineSize = stats.MagazineSize,
            fireRate = stats.FireRate,
            reloadTime = stats.ReloadTime,
            bulletForce = stats.BulletForce,
            movementSpeed = pc != null ? pc.MoveSpeed : stats.MovementSpeed,
            dashCooldown = pc != null ? pc.DashCooldown : stats.DashCooldown,
            armor = stats.Armor,
            lifeStealOnHit = stats.LifeStealOnHit,

            hasGravedigger = stats.HasGravedigger,
            hasExecutioner = stats.HasExecutioner,
            hasLastRound = stats.HasLastRound,
            hasGlassCannon = stats.HasGlassCannon,
            hasOvercharge = stats.HasOvercharge,
            hasPhaseDash = stats.HasPhaseDash,
            hasKineticBattery = stats.HasKineticBattery,
            hasSecondWind = stats.HasSecondWind,
            secondWindUsed = stats.SecondWindUsed,
            hasCombatMedic = stats.HasCombatMedic,
            hasAdrenalineRush = stats.HasAdrenalineRush,
            hasScavenger = stats.HasScavenger
        };

        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    public static void ClearSave()
    {
        if (PlayerPrefs.HasKey(SaveKey))
        {
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
        }
        PendingSaveToRestore = null;
    }

    public static string GetModifierDisplayName(LoopModifierType modifier)
    {
        switch (modifier)
        {
            case LoopModifierType.OverclockedEnemies: return "OVERCLOCKED HOSTILES (+20% ENEMY SPD, +1 XP/SHARD)";
            case LoopModifierType.GlassArena: return "GLASS ARENA (+25% ALL DAMAGE)";
            case LoopModifierType.SwarmProtocol: return "SWARM PROTOCOL (+1 ENEMY PER SPAWN)";
            case LoopModifierType.RichShards: return "SHARD SURGE (+35% BONUS SHARD DROP)";
            default: return "STANDARD PROTOCOL";
        }
    }
}