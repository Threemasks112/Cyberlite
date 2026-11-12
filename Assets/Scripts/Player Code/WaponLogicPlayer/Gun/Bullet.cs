using UnityEngine;

public class Bullet : MonoBehaviour
{
    public int damage = 25;
    public float lifeTime = 10f;
    public float speed = 40f;

    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = transform.forward * speed;
        }

        Destroy(gameObject, lifeTime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        EnemyAI enemy = collision.gameObject.GetComponent<EnemyAI>();
        if (enemy != null)
        {
            // Use the player's current Damage stat (falls back to the Inspector value if there's no StatsManager)
            int finalDamage = StatsManager.Instance != null ? StatsManager.Instance.Damage : damage;
            enemy.TakeDamage(finalDamage);
        }

        Destroy(gameObject);
    }
}