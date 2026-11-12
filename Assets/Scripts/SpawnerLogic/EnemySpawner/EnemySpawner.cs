using UnityEngine;
using System.Collections;


public class EnemySpawner : MonoBehaviour
{
    public Transform[] spawnPoints;
    public GameObject enemyEntity;
    public int enemyPerSpawn = 0;

    public void ActivateSpawner()
    {
        // Register every enemy up front. Enemies spawn with a delay, so registering
        // them one by one let enemyAlive hit 0 between spawns and the room counted
        // as "cleared" while enemies were still on their way.
        GameMaster gm = GameMaster.Instance;
        if (gm != null)
        {
            for (int i = 0; i < spawnPoints.Length * enemyPerSpawn; i++)
                gm.RegisterEnemy();
        }

        foreach (Transform spawner in spawnPoints)
        {
            StartCoroutine(SpawnAllEnemies(spawner));
        }
    }


    IEnumerator SpawnAllEnemies(Transform spawner)
    {
        for (int i = 0; i < enemyPerSpawn; i++)
        {
            Instantiate(enemyEntity, spawner.position, spawner.rotation);

            float waitTime = Random.Range(1f, 4f);
            yield return new WaitForSeconds(waitTime);
        }
    }

}
