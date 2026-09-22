using UnityEngine;

public class enemyHealthTest : MonoBehaviour
{
    //public GameObject deathVFX;
    private GameMaster gm;
    

    void Start()
    {
        gm =  Object.FindAnyObjectByType<GameMaster>();
    }
    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Bullet"))
        {
            
            Destroy(gameObject);

        }
    }
}
