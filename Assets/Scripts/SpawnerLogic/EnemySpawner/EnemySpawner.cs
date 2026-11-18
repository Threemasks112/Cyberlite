using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [Header("Spawner Settings")]
    public GameObject enemyEntity;
    public List<Transform> spawnPoints = new List<Transform>();
    public int enemyPerSpawn = 1;
    public float minSpawnDelay = 0.2f;
    public float maxSpawnDelay = 0.8f;

    private bool hasActivated = false;

    public void ActivateSpawner()
    {
        if (hasActivated) return;
        hasActivated = true;

        if (enemyEntity == null)
        {
            Debug.LogError($"EnemySpawner on '{gameObject.name}' has no enemyEntity assigned!", this);
            return;
        }

        if (spawnPoints == null || spawnPoints.Count == 0)
        {
            Debug.LogError($"EnemySpawner on '{gameObject.name}' has 0 spawnPoints assigned! Assign them on the Room prefab.", this);
            return;
        }

        StartCoroutine(SpawnAllEnemies());
    }

    private IEnumerator SpawnAllEnemies()
    {
        GameMaster gm = GameMaster.Instance != null ? GameMaster.Instance : Object.FindAnyObjectByType<GameMaster>();

        for (int s = 0; s < spawnPoints.Count; s++)
        {
            Transform point = spawnPoints[s];
            if (point == null)
            {
                Debug.LogWarning($"EnemySpawner on '{gameObject.name}': spawnPoints[{s}] is None (unassigned), skipping.", this);
                continue;
            }

            for (int i = 0; i < enemyPerSpawn; i++)
            {
                Instantiate(enemyEntity, point.position, point.rotation);

                if (gm != null)
                {
                    gm.RegisterEnemy();
                }

                if (maxSpawnDelay > 0f)
                {
                    float waitTime = Random.Range(minSpawnDelay, maxSpawnDelay);
                    yield return new WaitForSeconds(waitTime);
                }
            }
        }
    }
}