using UnityEngine;

public class Bullet : MonoBehaviour
{
    [HideInInspector] public int damage;
    [HideInInspector] public int criticalChance;
    [HideInInspector] public float criticalDamageMultiplyer;
    
    public float lifeTime = 10f;
    public float speed = 40f;
    private Rigidbody rb;

    void Start()
    {
        
        rb = GetComponent<Rigidbody>();
        rb.linearVelocity = transform.forward * speed;

      
        Destroy(gameObject, lifeTime);
    }

    private void OnCollisionEnter(Collision collision)
    {
      
        EnemyAI enemy = collision.gameObject.GetComponent<EnemyAI>();



        if (enemy != null)
        {
            int fullDamage = damage;
            
            if (Random.Range(0, 100) < criticalChance)
            {
                fullDamage = Mathf.RoundToInt(damage * criticalDamageMultiplyer);

                Debug.Log("CRITICAL HIT " + fullDamage);

            }

            enemy.TakeDamage(fullDamage);
        }

      
        Destroy(gameObject);
    }
}
