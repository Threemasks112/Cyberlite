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
    /// <summary>Fired when the boss room is cleared.</summary>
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
        if (randomSeed) seed = Environment.TickCount;
        rng = new System.Random(seed);
        Debug.Log($"MapGenerator: run seed {seed}");

        if (player == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        Depth = 0;
        LoadRoom(startRoomPrefab);
    }

    /// <summary>Called by Room when it is cleared: decide what the exit doors lead to.</summary>
    public void OnRoomCleared(Room room)
    {
        if (room != CurrentRoom) return;

        // Boss beaten
        if (Depth > roomsBeforeBoss)
        {
            Debug.Log("MapGenerator: run complete!");
            RunCompleted?.Invoke();
            return;
        }

        List<Room> options;
        if (Depth == roomsBeforeBoss)
        {
            options = new List<Room> { bossRoomPrefab };
        }
        else
        {
            int count = Depth == 0 ? startChoices : choicesPerRoom;
            var recent = history.GetRange(Mathf.Max(0, history.Count - avoidRecent),
                                          Mathf.Min(avoidRecent, history.Count));
            options = combatPool.PickDistinct(rng, count, Depth + 1, recent);
        }

        if (options.Count > room.exits.Count)
            Debug.LogWarning($"Room '{room.name}' has {room.exits.Count} exits but {options.Count} choices were generated.");

        for (int i = 0; i < room.exits.Count; i++)
            room.exits[i].Setup(i < options.Count ? options[i] : null);
    }

    /// <summary>Called by RoomDoor when the player walks through an open door.</summary>
    public void TakeDoor(RoomDoor door)
    {
        if (transitioning || door.Destination == null || Time.unscaledTime < nextDoorTime) return;
        StartCoroutine(TransitionTo(door.Destination));
    }

    /// <summary>True while the loading screen between rooms is up (the pause menu stays closed meanwhile).</summary>
    public static bool IsTransitioning { get; private set; }

    // Covers the screen and swaps the room behind it. The game keeps running underneath, with the player's
    // input locked, so a dash, the slow motion and any animation finish in the old room instead of the new one.
    private IEnumerator TransitionTo(Room destination)
    {
        transitioning = true;
        IsTransitioning = true;

        var controller = player != null ? player.GetComponent<PlayerController>() : null;
        var ghosts = player != null ? player.GetComponent<DashGhost>() : null;
        if (controller != null) controller.SetInputLocked(true);

        var screen = RoomLoadingScreen.Instance;
        string from = RoomLabel(Depth);
        string to = RoomLabel(Depth + 1);

        if (screen != null) yield return screen.Cover(from, to);

        // Fully covered now: any dash ghosts still around are removed so none follow into the next room
        if (ghosts != null) ghosts.ClearGhosts();

        // Animations play out during the run, still in the old room
        if (screen != null) yield return screen.Run();
        else yield return new WaitForSecondsRealtime(0.4f);

        // The dash slow motion has had time to recover, but make sure the new room starts at normal speed
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        if (ghosts != null) ghosts.ClearGhosts();

        Depth++;
        LoadRoom(destination);

        // One frame for the player and animator to settle at the new spawn point before it is shown
        yield return null;

        if (screen != null) yield return screen.Uncover();

        if (controller != null) controller.SetInputLocked(false);

        nextDoorTime = Time.unscaledTime + 0.25f;
        IsTransitioning = false;
        transitioning = false;
    }

    private string RoomLabel(int depth)
    {
        if (depth == 0) return "START";
        if (IsBossDepth(depth)) return "BOSS";
        return "ROOM " + depth.ToString("00");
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
        CurrentRoom.name = $"{prefab.name} (depth {Depth})";
        if (Depth > 0 && Depth <= roomsBeforeBoss) history.Add(prefab);

        TeleportPlayer(CurrentRoom.playerSpawn != null ? CurrentRoom.playerSpawn : CurrentRoom.transform);

        CurrentRoom.Enter();
        RoomEntered?.Invoke(CurrentRoom, Depth);
    }

    private void TeleportPlayer(Transform target)
    {
        if (player == null) return;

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
    }
}