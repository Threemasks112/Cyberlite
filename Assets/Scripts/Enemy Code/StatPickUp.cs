using UnityEngine;

public class StatPickUp : MonoBehaviour
{
    public int levelUpValue = 1;

    private void OnTriggerEnter(Collider other)
    {
        if(other.CompareTag("Player"))
        {
            GameMaster.Instance.AddXP(levelUpValue);

            Destroy(gameObject);
        }
    }

}
