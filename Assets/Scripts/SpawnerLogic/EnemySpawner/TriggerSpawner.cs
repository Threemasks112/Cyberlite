using UnityEngine;

public class TriggerSpawner : MonoBehaviour
{
    
   public EnemySpawner spawner;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // Spawner must be active, coroutines can't run on an inactive GameObject
            spawner.gameObject.SetActive(true);
            spawner.ActivateSpawner();
            gameObject.SetActive(false);
        }
    }
}
