using UnityEngine;
using System.Collections;

public class TriggerSpawner : MonoBehaviour
{
    public EnemySpawner spawner;

    [Header("Spawn Settings")]
    public float delayBeforeSpawn = 1.5f; // Adjust this in the Inspector!

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // 1. Disable the collider immediately so the player can't trigger it twice during the delay
            Collider col = GetComponent<Collider>();
            if (col != null) col.enabled = false;

            // 2. Start the delay timer
            StartCoroutine(DelayedSpawnRoutine());
        }
    }

    private IEnumerator DelayedSpawnRoutine()
    {
        // Pause execution for the set amount of seconds
        yield return new WaitForSeconds(delayBeforeSpawn);

        // 1. Activate the spawner
        if (spawner != null)
        {
            spawner.gameObject.SetActive(true);
            spawner.ActivateSpawner();
        }

        // 2. Lock the doors
        if (GameMaster.Instance != null)
        {
            GameMaster.Instance.CloseDoors();
        }

        // 3. Disable this trigger completely
        gameObject.SetActive(false);
    }
}