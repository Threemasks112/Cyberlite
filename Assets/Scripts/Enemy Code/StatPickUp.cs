using UnityEngine;

public class StatPickUp : MonoBehaviour
{
    public int levelUpValue = 1;

    private void OnTriggerEnter(Collider other)
    {
        if(other.CompareTag("Player") && !PlayerHealth.PlayerIsDead)
        {
            GameMaster.Instance.AddXP(levelUpValue);

            Destroy(gameObject);
        }
    }

}
