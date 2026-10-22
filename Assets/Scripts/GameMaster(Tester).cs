using UnityEngine;
using System.Collections;


public class GameMaster : MonoBehaviour
{
    [Header("Spawners")]
    public GameObject enemySpawner1;
    public GameObject enemySpawner2;
    public GameObject enemySpawner3;
    public GameObject enemySpawner4;
    
    [Header("Trigers for spawners")]
    public  GameObject SpawnTrigger1;
    public  GameObject SpawnTrigger2;
    public  GameObject SpawnTrigger3;
    public  GameObject SpawnTrigger4;

    public  GameObject levelUpScreen;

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
    }


    void RunGame()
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
        }
    }

    public void AddXP(int amount)
    {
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
        enemySpawner1.SetActive(false);
        enemySpawner2.SetActive(false);
        enemySpawner3.SetActive(false);
        enemySpawner4.SetActive(false);
    }

    private void SpawnTriggerActive()
    {
        SpawnTrigger1.SetActive(true);
        SpawnTrigger2.SetActive(true);
        SpawnTrigger3.SetActive(true);
        SpawnTrigger4.SetActive(true); 
    }
    
    private void SpawnTriggerDeactive()
    {
        SpawnTrigger1.SetActive(false);
        SpawnTrigger2.SetActive(false);
        SpawnTrigger3.SetActive(false);
        SpawnTrigger4.SetActive(false);
    }


}
