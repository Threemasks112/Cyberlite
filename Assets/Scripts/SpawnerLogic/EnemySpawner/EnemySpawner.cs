using System.Collections;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [Header("Spawner Settings")]
    public GameObject enemyEntity;
    public Transform[] spawnPoints;
    public int enemyPerSpawn = 1;
    public int maxEnemiesPerSpawn = 4;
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

        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogError($"EnemySpawner on '{gameObject.name}' has 0 spawnPoints assigned! Assign them on the Room prefab.", this);
            return;
        }

        StartCoroutine(SpawnAllEnemies());
    }

    private IEnumerator SpawnAllEnemies()
    {
        GameMaster gm = GameMaster.Instance != null ? GameMaster.Instance : Object.FindAnyObjectByType<GameMaster>();

        int effectiveCount = enemyPerSpawn;
        if (GameModeState.IsEndlessMode && GameModeState.ActiveModifier == LoopModifierType.SwarmProtocol)
        {
            effectiveCount = Mathf.Min(Mathf.Max(enemyPerSpawn, maxEnemiesPerSpawn), enemyPerSpawn + 1);
        }

        for (int s = 0; s < spawnPoints.Length; s++)
        {
            Transform point = spawnPoints[s];
            if (point == null)
            {
                Debug.LogWarning($"EnemySpawner on '{gameObject.name}': spawnPoints[{s}] is None (unassigned), skipping.", this);
                continue;
            }

            for (int i = 0; i < effectiveCount; i++)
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