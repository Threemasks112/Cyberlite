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

            // Lock the player in by turning on every door in GameMaster's Doors list
            GameMaster.Instance.CloseDoors();

            gameObject.SetActive(false);
        }
    }
}
