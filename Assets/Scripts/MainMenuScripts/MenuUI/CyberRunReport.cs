using TMPro;
using UnityEngine;

// Fills in the run report on the death screen each time it opens.
public class CyberRunReport : MonoBehaviour
{
    [SerializeField] private TMP_Text roomsValue;
    [SerializeField] private TMP_Text killsValue;
    [SerializeField] private TMP_Text levelValue;
    [SerializeField] private TMP_Text timeValue;
    [SerializeField] private TMP_Text seedText;

    [Tooltip("Tick on the victory screen: the room the player is standing in (the boss room) was cleared too")]
    [SerializeField] private bool countCurrentRoom;

    public void Configure(TMP_Text rooms, TMP_Text kills, TMP_Text level, TMP_Text time, TMP_Text seed, bool includeCurrentRoom = false)
    {
        countCurrentRoom = includeCurrentRoom;
        roomsValue = rooms;
        killsValue = kills;
        levelValue = level;
        timeValue = time;
        seedText = seed;
    }

    private void OnEnable()
    {
        GameMaster gameMaster = GameMaster.Instance;
        MapGenerator map = MapGenerator.Instance;

        // Going through a door means the room before it was cleared, so the depth is the number of cleared rooms
        int cleared = map != null ? map.Depth + (countCurrentRoom ? 1 : 0) : 0;
        Set(roomsValue, map != null ? cleared.ToString("00") : "--");
        Set(killsValue, gameMaster != null ? gameMaster.enemiesKilled.ToString("00") : "--");
        Set(levelValue, gameMaster != null ? gameMaster.playerlevel.ToString("00") : "--");

        int seconds = Mathf.FloorToInt(Time.timeSinceLevelLoad);
        Set(timeValue, (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00"));

        Set(seedText, map != null ? "RUN SEED // " + map.Seed : "");
    }

    private static void Set(TMP_Text text, string value)
    {
        if (text != null) text.text = value;
    }
}
