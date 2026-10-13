using UnityEngine;

public class Bullet : MonoBehaviour
{
    public int damage = 25;
    public int critChance = 0;
    public float critDamageMultiplyer = 1f;
    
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
            
            if (Random.Range(0, 100) < critChance)
            {
                fullDamage = Mathf.RoundToInt(damage * critDamageMultiplyer);

                Debug.Log("CRITICAL HIT " + fullDamage);

            }

            enemy.TakeDamage(fullDamage);
        }

      
        Destroy(gameObject);
    }
}
