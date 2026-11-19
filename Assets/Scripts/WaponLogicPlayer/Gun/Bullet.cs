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
            rb.useGravity = false;
            rb.linearVelocity = transform.forward * speed;
        }

        Destroy(gameObject, lifeTime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Ignore the player and gun colliders on spawn
        if (collision.gameObject.CompareTag("Player") || collision.transform.root.CompareTag("Player"))
            return;

        int finalDamage = StatsManager.Instance != null ? StatsManager.Instance.Damage : damage;

        EnemyAI enemy = collision.gameObject.GetComponentInParent<EnemyAI>();
        if (enemy != null)
        {
            enemy.TakeDamage(finalDamage);
        }

        BossAI boss = collision.gameObject.GetComponentInParent<BossAI>();
        if (boss != null)
        {
            boss.TakeDamage(finalDamage);
        }

        Destroy(gameObject);
    }
}