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
        // Ignore the player and gun colliders on spawn
        if (collision.gameObject.CompareTag("Player") || collision.transform.root.CompareTag("Player"))
            return;

        EnemyAI enemy = collision.gameObject.GetComponentInParent<EnemyAI>();
        if (enemy != null)
        {
            int finalDamage = StatsManager.Instance != null ? StatsManager.Instance.RollBulletDamage() : damage;
            enemy.TakeDamage(finalDamage);
        }

        Destroy(gameObject);
    }
}