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

    public static event System.Action RoomCleared;
    public int enemyAlive = 0;
    public int enemiesKilled = 0;
    public int playerlevel = 1;
    public int experienceForLevelUp = 5;
    public int maxExperienceForLevelUp = 30;
    public int currentXP = 0;
    private void Awake()
    {
        Instance = this;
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
        enemiesKilled++;

        if (StatsManager.Instance != null)
        {
            StatsManager.Instance.TriggerOnEnemyKilled();
        }

        if (enemyAlive <= 0)
        {
            enemyAlive = 0;

            OpenDoors();
            RoomCleared?.Invoke();
        }
    }

    public void AddXP(int amount)
    {
        currentXP += amount;

        if (currentXP >= experienceForLevelUp)
        {
            levelUp();
        }
    }

    public void levelUp()
    {
        int requiredForThisLevel = experienceForLevelUp;
        playerlevel++;
        currentXP = Mathf.Max(0, currentXP - requiredForThisLevel);
        experienceForLevelUp = Mathf.Min(maxExperienceForLevelUp, experienceForLevelUp + 3);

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

    public void SpawnTriggerDeactive()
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