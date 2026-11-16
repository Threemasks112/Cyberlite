using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Put this on the ROOT of every room prefab (start room, combat rooms, boss room).
/// </summary>
public class Room : MonoBehaviour
{
    [Tooltip("Where the player is placed when entering this room.")]
    public Transform playerSpawn;

    [Tooltip("Exit doors. The generator fills as many as it needs; unused ones stay sealed.")]
    public List<RoomDoor> exits = new List<RoomDoor>();

    [Tooltip("Barriers that close when combat starts (handed to GameMaster.Doors).")]
    public List<GameObject> lockDoors = new List<GameObject>();

    [Tooltip("Tick for rooms with no enemies (start area, shops, rest rooms). Exits open immediately.")]
    public bool startsCleared = false;

    [Tooltip("Extra Y rotation (degrees) for this room only, added on top of MapGenerator's Room Rotation. Use to fix a single room that was built facing a different way.")]
    public float extraYRotation = 0f;

    public bool IsCleared { get; private set; }

    /// <summary>Called by MapGenerator right after the room is spawned.</summary>
    public void Enter()
    {
        foreach (var door in exits)
            if (door != null) door.Setup(null); // sealed until the room is cleared

        var gm = GameMaster.Instance;
        if (gm != null)
        {
            gm.Doors = new List<GameObject>(lockDoors);
            gm.enemyAlive = 0;
            gm.OpenDoors(); // start with the lock doors open, TriggerSpawner closes them
        }

        GameMaster.RoomCleared += HandleRoomCleared;

        if (startsCleared)
            MarkCleared();
    }

    private void OnDestroy()
    {
        GameMaster.RoomCleared -= HandleRoomCleared;
    }

    private void HandleRoomCleared()
    {
        MarkCleared();
    }

    public void MarkCleared()
    {
        if (IsCleared) return;
        IsCleared = true;

        if (MapGenerator.Instance != null)
            MapGenerator.Instance.OnRoomCleared(this);
    }
}
