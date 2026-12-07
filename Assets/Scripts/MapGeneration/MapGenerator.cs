using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MapGenerator : MonoBehaviour
{
    public static MapGenerator Instance { get; private set; }

    [Header("Rooms")]
    [SerializeField] private Room startRoomPrefab;
    [SerializeField] private RoomPool combatPool;
    [SerializeField] private Room bossRoomPrefab;

    [Header("Endless Mode Pools (Optional - Loop 2+)")]
    [Tooltip("Optional pool of special combat rooms unlocked starting on Loop 2. Leave empty to keep using Combat Pool.")]
    [SerializeField] private RoomPool endlessCombatPool;
    [Tooltip("Optional list of special boss rooms unlocked starting on Loop 2. Leave empty to keep using Boss Room Prefab.")]
    [SerializeField] private List<Room> endlessBossPrefabs = new List<Room>();

    [Header("Run Layout")]
    [Tooltip("Number of combat rooms the player clears before the boss.")]
    [SerializeField, Min(1)] private int roomsBeforeBoss = 4;
    [Tooltip("Doors offered in the start area.")]
    [SerializeField, Min(1)] private int startChoices = 3;
    [Tooltip("Doors offered after each cleared combat room.")]
    [SerializeField, Min(1)] private int choicesPerRoom = 2;
    [Tooltip("Don't offer rooms played within the last N rooms (if the pool is big enough).")]
    [SerializeField, Min(0)] private int avoidRecent = 2;

    [Header("Seed (same seed = same run)")]
    [SerializeField] private bool randomSeed = true;
    [SerializeField] private int seed = 0;

    [Header("Placement")]
    [SerializeField] private Vector3 roomOrigin = Vector3.zero;
    [Tooltip("Rotation applied to every spawned room (degrees). Y = 45 lines rooms up with the isometric camera.")]
    [SerializeField] private Vector3 roomRotation = new Vector3(0f, 45f, 0f);
    [Tooltip("Leave empty to find the object tagged 'Player'.")]
    [SerializeField] private Transform player;

    /// <summary>Fired when a room is spawned. Args: room, depth (0 = start, roomsBeforeBoss+1 = boss).</summary>
    public event Action<Room, int> RoomEntered;
    /// <summary>Fired when the boss room is cleared in Standard Mode.</summary>
    public event Action RunCompleted;

    public int Depth { get; private set; }
    public int RoomsBeforeBoss => roomsBeforeBoss;
    /// <summary>True for the depth the boss room is loaded at.</summary>
    public bool IsBossDepth(int depth) => depth > roomsBeforeBoss;
    public int Seed => seed;
    public Room CurrentRoom { get; private set; }

    private System.Random rng;
    private readonly List<Room> history = new List<Room>();
    private bool transitioning;
    private float nextDoorTime;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (player == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        EndlessRunSaveData savedRun = GameModeState.PendingSaveToRestore;
        if (savedRun != null)
        {
            seed = savedRun.seed;
            rng = new System.Random(seed);
            RestoreSavedPlayerState(savedRun);
            GameModeState.ConsumePendingSave();

            Depth = Mathf.Clamp(savedRun.depth, 0, roomsBeforeBoss + 1);
            Room roomToLoad = ResolveRoomForSavedDepth(Depth);
            Debug.Log($"MapGenerator: Resumed Endless Loop {GameModeState.LoopCount} at Depth {Depth} (seed {seed})");
            LoadRoom(roomToLoad);
            return;
        }

        if (randomSeed) seed = Environment.TickCount;
        rng = new System.Random(seed);
        Debug.Log($"MapGenerator: run seed {seed} | Endless: {GameModeState.IsEndlessMode}");

        Depth = 0;
        LoadRoom(startRoomPrefab);
    }

    private Room ResolveRoomForSavedDepth(int targetDepth)
    {
        if (targetDepth <= 0) return startRoomPrefab;
        if (IsBossDepth(targetDepth)) return PickBossForCurrentLoop();

        List<Room> picked = PickCombatRooms(1, targetDepth, null);
        return picked.Count > 0 && picked[0] != null ? picked[0] : startRoomPrefab;
    }

    private void RestoreSavedPlayerState(EndlessRunSaveData data)
    {
        StatsManager stats = StatsManager.Instance;
        if (stats != null)
        {
            stats.Damage = data.damage;
            stats.CriticalChance = data.criticalChance;
            stats.CriticalDamageMultiplyer = data.criticalDamageMultiplyer;
            stats.MagazineSize = data.magazineSize;
            stats.FireRate = data.fireRate;
            stats.ReloadTime = data.reloadTime;
            stats.BulletForce = data.bulletForce;
            stats.MovementSpeed = data.movementSpeed;
            stats.DashCooldown = data.dashCooldown;
            stats.Armor = data.armor;
            stats.LifeStealOnHit = data.lifeStealOnHit;
            stats.CurrentHealth = data.maxHealth;

            stats.HasGravedigger = data.hasGravedigger;
            stats.HasExecutioner = data.hasExecutioner;
            stats.HasLastRound = data.hasLastRound;
            stats.HasGlassCannon = data.hasGlassCannon;
            stats.HasOvercharge = data.hasOvercharge;
            stats.HasPhaseDash = data.hasPhaseDash;
            stats.HasKineticBattery = data.hasKineticBattery;
            stats.HasSecondWind = data.hasSecondWind;
            stats.SecondWindUsed = data.secondWindUsed;
            stats.HasCombatMedic = data.hasCombatMedic;
            stats.HasAdrenalineRush = data.hasAdrenalineRush;
            stats.HasScavenger = data.hasScavenger;
        }

        GameMaster gm = GameMaster.Instance;
        if (gm != null)
        {
            gm.playerlevel = Mathf.Max(1, data.playerLevel);
            gm.currentXP = Mathf.Max(0, data.currentXP);
            gm.experienceForLevelUp = Mathf.Max(1, data.experienceForLevelUp);
        }

        PlayerController pc = player != null ? player.GetComponent<PlayerController>() : FindFirstObjectByType<PlayerController>();
        if (pc != null)
        {
            float speedDiff = data.movementSpeed - pc.MoveSpeed;
            if (Mathf.Abs(speedDiff) > 0.001f) pc.AddMoveSpeed(speedDiff);

            float cdDiff = pc.DashCooldown - data.dashCooldown;
            if (Mathf.Abs(cdDiff) > 0.001f) pc.ReduceDashCooldown(cdDiff);
        }

        PlayerHealth ph = player != null ? player.GetComponent<PlayerHealth>() : FindFirstObjectByType<PlayerHealth>();
        if (ph != null)
        {
            ph.maxHealth = Mathf.Max(1, data.maxHealth);
            ph.currentHealth = Mathf.Clamp(data.currentHealth, 1, ph.maxHealth);
        }
    }

    /// <summary>Called by Room when it is cleared: decide what the exit doors lead to.</summary>
    public void OnRoomCleared(Room room)
    {
        if (room != CurrentRoom) return;

        // Boss beaten
        if (Depth > roomsBeforeBoss)
        {
            if (!GameModeState.IsEndlessMode)
            {
                Debug.Log("MapGenerator: run complete!");
                RunCompleted?.Invoke();
                return;
            }

            // Endless Mode: advance to next loop, roll a modifier, reset depth, and open the boss room exit door(s)
            GameModeState.AdvanceToNextLoop(rng);
            Depth = 0;
            history.Clear();

            int endlessExitCount = Mathf.Max(1, room.exits.Count);
            List<Room> nextLoopOptions = PickCombatRooms(endlessExitCount, 1, null);
            if (nextLoopOptions.Count == 0 && combatPool != null)
            {
                nextLoopOptions = combatPool.PickDistinct(rng, endlessExitCount, 1, null);
            }

            for (int i = 0; i < room.exits.Count; i++)
            {
                if (room.exits[i] != null)
                {
                    room.exits[i].Setup(i < nextLoopOptions.Count ? nextLoopOptions[i] : null);
                }
            }

            // Save right after beating the boss so the player can safely quit before or after stepping through the red door
            GameModeState.SaveCurrentRun(Depth, seed);
            return;
        }

        List<Room> options;
        if (Depth == roomsBeforeBoss)
        {
            options = new List<Room> { PickBossForCurrentLoop() };
        }
        else
        {
            int count = Depth == 0 ? startChoices : choicesPerRoom;
            var recent = history.GetRange(Mathf.Max(0, history.Count - avoidRecent),
                                          Mathf.Min(avoidRecent, history.Count));
            options = PickCombatRooms(count, Depth + 1, recent);
        }

        if (options.Count > room.exits.Count)
            Debug.LogWarning($"Room '{room.name}' has {room.exits.Count} exits but {options.Count} choices were generated.");

        for (int i = 0; i < room.exits.Count; i++)
        {
            if (room.exits[i] != null)
                room.exits[i].Setup(i < options.Count ? options[i] : null);
        }
    }

    private Room PickBossForCurrentLoop()
    {
        // Loop 1 always uses the standard boss; Loop 2+ can also pick from endlessBossPrefabs if assigned
        if (GameModeState.IsEndlessMode && GameModeState.LoopCount >= 2 && endlessBossPrefabs != null && endlessBossPrefabs.Count > 0)
        {
            List<Room> validBosses = new List<Room>();
            if (bossRoomPrefab != null) validBosses.Add(bossRoomPrefab);

            for (int i = 0; i < endlessBossPrefabs.Count; i++)
            {
                if (endlessBossPrefabs[i] != null && !validBosses.Contains(endlessBossPrefabs[i]))
                {
                    validBosses.Add(endlessBossPrefabs[i]);
                }
            }

            if (validBosses.Count > 0)
            {
                return validBosses[rng.Next(0, validBosses.Count)];
            }
        }

        return bossRoomPrefab;
    }

    private List<Room> PickCombatRooms(int count, int targetDepth, ICollection<Room> recent)
    {
        bool useEndlessPool = GameModeState.IsEndlessMode
            && GameModeState.LoopCount >= 2
            && endlessCombatPool != null
            && endlessCombatPool.rooms != null
            && endlessCombatPool.rooms.Count > 0;

        if (!useEndlessPool)
        {
            return combatPool.PickDistinct(rng, count, targetDepth, recent);
        }

        // Draw from endlessCombatPool on Loop 2+, topping up from combatPool if endlessCombatPool doesn't have enough rooms yet
        List<Room> picked = endlessCombatPool.PickDistinct(rng, count, targetDepth, recent);
        if (picked.Count < count && combatPool != null)
        {
            HashSet<Room> combinedAvoid = recent != null ? new HashSet<Room>(recent) : new HashSet<Room>();
            for (int i = 0; i < picked.Count; i++) combinedAvoid.Add(picked[i]);

            List<Room> fallback = combatPool.PickDistinct(rng, count - picked.Count, targetDepth, combinedAvoid);
            picked.AddRange(fallback);
        }

        return picked;
    }

    /// <summary>Called by RoomDoor when the player walks through an open door.</summary>
    public void TakeDoor(RoomDoor door)
    {
        if (transitioning || door.Destination == null || Time.unscaledTime < nextDoorTime) return;
        StartCoroutine(TransitionTo(door.Destination));
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    [Header("Debug Cheats (Editor / Development Build only)")]
    [SerializeField] private KeyCode cheatBossRoomKey = KeyCode.B;

    private void Update()
    {
        if (Input.GetKeyDown(cheatBossRoomKey))
            CheatJumpToBossRoom();
    }
#endif

    /// <summary>Debug cheat: skip straight to the boss room for the current loop.</summary>
    public void CheatJumpToBossRoom()
    {
        if (transitioning) return;
        if (IsBossDepth(Depth))
        {
            Debug.Log("[Cheat] Already in the boss room.");
            return;
        }

        Room boss = PickBossForCurrentLoop();
        if (boss == null)
        {
            Debug.LogWarning("[Cheat] No boss room prefab assigned on MapGenerator.");
            return;
        }

        Debug.Log("[Cheat] Jumping to boss room.");
        Depth = roomsBeforeBoss; // TransitionTo does Depth++ -> lands on boss depth
        StartCoroutine(TransitionTo(boss));
    }

    /// <summary>True while the loading screen between rooms is up (the pause menu stays closed meanwhile).</summary>
    public static bool IsTransitioning { get; private set; }

    private IEnumerator TransitionTo(Room destination)
    {
        transitioning = true;
        IsTransitioning = true;

        var controller = player != null ? player.GetComponent<PlayerController>() : null;
        var ghosts = player != null ? player.GetComponent<DashGhost>() : null;
        if (controller != null) controller.SetInputLocked(true);

        var screen = RoomLoadingScreen.Instance;

        if (screen != null) yield return screen.Cover();

        if (ghosts != null) ghosts.ClearGhosts();

        if (screen != null) yield return screen.Run();
        else yield return new WaitForSecondsRealtime(0.4f);

        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        if (ghosts != null) ghosts.ClearGhosts();
        StatPickUp.ClearAllPickups();

        Depth++;
        LoadRoom(destination);

        yield return null;

        if (screen != null) yield return screen.Uncover();

        if (controller != null) controller.SetInputLocked(false);

        nextDoorTime = Time.unscaledTime + 0.25f;
        IsTransitioning = false;
        transitioning = false;
    }

    private void OnDestroy()
    {
        IsTransitioning = false;
    }

    private void LoadRoom(Room prefab)
    {
        if (prefab == null)
        {
            Debug.LogError($"MapGenerator: no room prefab for depth {Depth}.");
            return;
        }

        if (CurrentRoom != null)
        {
            CurrentRoom.gameObject.SetActive(false);
            Destroy(CurrentRoom.gameObject);
        }

        var rotation = Quaternion.Euler(roomRotation) * Quaternion.Euler(0f, prefab.extraYRotation, 0f);
        CurrentRoom = Instantiate(prefab, roomOrigin, rotation);
        CurrentRoom.name = $"{prefab.name} (Loop {GameModeState.LoopCount} - Depth {Depth})";
        if (Depth > 0 && Depth <= roomsBeforeBoss) history.Add(prefab);

        TeleportPlayer(CurrentRoom.playerSpawn != null ? CurrentRoom.playerSpawn : CurrentRoom.transform);

        CurrentRoom.Enter();
        RoomEntered?.Invoke(CurrentRoom, Depth);

        // Auto-save at the start of every room in Endless Mode
        if (GameModeState.IsEndlessMode)
        {
            GameModeState.SaveCurrentRun(Depth, seed);
        }
    }

    private void TeleportPlayer(Transform target)
    {
        if (player == null) return;

        var cc = player.GetComponent<CharacterController>();
        bool ccWasEnabled = cc != null && cc.enabled;
        if (ccWasEnabled) cc.enabled = false;

        var rb = player.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = target.position;
            rb.rotation = target.rotation;
        }
        player.SetPositionAndRotation(target.position, target.rotation);
        Physics.SyncTransforms();

        if (ccWasEnabled) cc.enabled = true;
    }
}