using UnityEngine;

public class TriggerSpawner : MonoBehaviour
{
    
   public EnemySpawner spawner;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            spawner.ActivateSpawner();
            gameObject.SetActive(false);
        }
    }
}
