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
            float speedMultiplier = StatsManager.Instance != null ? StatsManager.Instance.BulletSpeedMultiplier : 1f;
            rb.linearVelocity = transform.forward * speed * speedMultiplier;
        }

        Destroy(gameObject, lifeTime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        EnemyAI enemy = collision.gameObject.GetComponentInParent<EnemyAI>();
        if (enemy != null)
        {
            enemy.TakeDamage(damage);
        }

        BossAI boss = collision.gameObject.GetComponentInParent<BossAI>();
        if (boss != null)
        {
            boss.TakeDamage(damage);
        }

        Destroy(gameObject);
    }
}