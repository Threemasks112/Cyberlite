using UnityEngine;
using System.Collections;


public class GameMaster : MonoBehaviour
{
    
    public GameObject enemySpawner1;
    public GameObject enemySpawner2;
    public GameObject enemySpawner3;
    public GameObject enemySpawner4;
    
    public  GameObject SpawnTrigger1;
    public  GameObject SpawnTrigger2;
    public  GameObject SpawnTrigger3;
    public  GameObject SpawnTrigger4;

    public  GameObject levelUpScreen;

    public int enemyAlive = 0;
    public int enemiesKilled = 0;

    public int playerlevel = 1;
    public int killCountForLevel = 10;

   
   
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
        enemiesKilled++;

        if(enemiesKilled >= killCountForLevel)
        {
            enemiesKilled = 0;
            playerlevel++;

            LevelUp();
        }
        
        if(enemyAlive <= 0)
        {
           SpawnTriggerActive();
        }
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

    private void LevelUp()
    {   
        killCountForLevel += 10;

        Debug.Log("LEVEL UP!!");

        Time.timeScale = 0f;

        levelUpScreen.SetActive(true);
    }

}
