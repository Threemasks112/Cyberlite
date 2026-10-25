using UnityEngine;
using System.Collections;
using System.Collections.Generic;


public class GameMaster : MonoBehaviour
{
    [Header("Spawners")]
    public List<GameObject> enemySpawners = new List<GameObject>();

    [Header("Trigers for spawners")]
    public List<GameObject> spawnTriggers = new List<GameObject>();

    [Header("Doors")]
    public List<GameObject> Doors = new List<GameObject>();

    public GameObject levelUpScreen;

    [Header("Level Up logic and enemy tracker")]
    public static GameMaster Instance;
    public int enemyAlive = 0;
    public int enemiesKilled = 0;
    public int playerlevel = 1;
    public int experienceForLevelUp = 5;
    public int currentXP = 0;



    private void Awake()
    {
        Instance = this;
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

        if(enemyAlive <= 0)
        {
            SpawnTriggerActive();
            OpenDoors();
        }
    }

    public void AddXP(int amount)
    {
        currentXP += amount;
        currentXP += amount;

        Debug.Log("XP: " + currentXP + "/" + experienceForLevelUp);

        if(currentXP >= experienceForLevelUp)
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

        levelUpScreen.SetActive(true);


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

    private void SpawnTriggerActive()
    {
        foreach (GameObject trigger in spawnTriggers)
        {
            trigger.SetActive(true);
        }
    }


    private void SpawnTriggerDeactive()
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
            door.SetActive(false);
        }
    }

    public void CloseDoors()
    {
        foreach (GameObject door in Doors)
        {
            door.SetActive(true);
        }
    }

}
