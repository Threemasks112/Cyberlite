using UnityEngine;
using System.Collections;


public class EnemySpawner : MonoBehaviour
{
    public Transform[] spawnPoints;
    public GameObject enemyEntity;
    public int enemyPerSpawn = 0;
    
    public void ActivateSpawner()
    {
        foreach(Transform spawner in spawnPoints)
        {
            StartCoroutine(SpawnAllEnemies(spawner));
        }        
    }

    
    IEnumerator SpawnAllEnemies(Transform spawner)
    {
        GameMaster gm = Object.FindAnyObjectByType<GameMaster>();
             
        for (int i = 0; i < enemyPerSpawn; i++)
            {
                Instantiate(enemyEntity, spawner.position, spawner.rotation);

                gm.RegisterEnemy();

                float waitTime = Random.Range(1f, 4f);
                yield return new WaitForSeconds(waitTime);
            }        
    }

}