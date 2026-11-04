using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class GameMaster : MonoBehaviour
{
    [Header("Spawners")]
    public List<GameObject> enemySpawners = new List<GameObject>();

    [Header("Triggers for spawners")]
    public List<GameObject> spawnTriggers = new List<GameObject>();

    [Header("Doors")]
    public List<GameObject> Doors = new List<GameObject>();

    public GameObject levelUpScreen;

    [Header("Level Up logic and enemy tracker")]
    public static GameMaster Instance;

    /// <summary>Fired when the last alive enemy dies (used by the map generator's Room).</summary>
    public static event System.Action RoomCleared;
    public int enemyAlive = 0;
    public int enemiesKilled = 0;
    public int playerlevel = 1;
    public int experienceForLevelUp = 5;
    public int currentXP = 0;

    private void Awake()
    {
        Instance = this; // Cleaned up duplicate line
    }

    void Start()
    {
        SpawnDeactive();
        SpawnTriggerActive();
    }

    public void RegisterEnemy()
    {
        enemyAlive++;
    }

    public void RegisterDeadEnemy()
    {
        enemyAlive--;
        enemiesKilled++; // Increment kill count tracking

        if (enemyAlive <= 0)
        {
            enemyAlive = 0; // Guard against negative counts

            OpenDoors();
            RoomCleared?.Invoke();
        }
    }

    public void AddXP(int amount)
    {
        currentXP += amount; // Cleaned up duplicate line

        Debug.Log("XP: " + currentXP + "/" + experienceForLevelUp);

        if (currentXP >= experienceForLevelUp)
        {
            levelUp();
        }
    }

    public void levelUp()
    {
        playerlevel++;
        currentXP = 0;
        experienceForLevelUp += 5;

        Debug.Log("Level Up !!");
        Debug.Log("Current Level: " + playerlevel);

        if (levelUpScreen != null)
            levelUpScreen.SetActive(true);

        if (UpgradeManager.Instance != null)
            UpgradeManager.Instance.GenerateChoices();

        Time.timeScale = 0f;
    }

    private void SpawnDeactive()
    {
        foreach (GameObject spawner in enemySpawners)
        {
            spawner.SetActive(false);
        }
    }

    public void SpawnTriggerActive()
    {
        foreach (GameObject trigger in spawnTriggers)
        {
            trigger.SetActive(true);
        }
    }

    public void SpawnTriggerDeactive() // Made public so triggers can call it
    {
        foreach (GameObject trigger in spawnTriggers)
        {
            trigger.SetActive(false);
        }
    }

    public void OpenDoors()
    {
        foreach (GameObject door in Doors)
        {
            if (door != null) door.SetActive(false);
        }
    }

    public void CloseDoors()
    {
        foreach (GameObject door in Doors)
        {
            if (door != null) door.SetActive(true);
        }
    }
}