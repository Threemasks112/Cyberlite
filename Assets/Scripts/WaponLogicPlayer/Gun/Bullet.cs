using UnityEngine;

public class Bullet : MonoBehaviour
{
    public int damage = 25;
    public float lifeTime = 10f;
    public float speed = 40f;

    private Rigidbody rb;
    private bool _hasHit;
    private bool _forceCrit;
    private float _damageMultiplier = 1f;

    public void ConfigureShot(bool forceCrit, float damageMultiplier)
    {
        _forceCrit = forceCrit;
        _damageMultiplier = damageMultiplier;
    }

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
        if (_hasHit) return;

        // Ignore the player and gun colliders on spawn
        if (collision.gameObject.CompareTag("Player") || collision.transform.root.CompareTag("Player"))
            return;

        _hasHit = true;

        StatsManager stats = StatsManager.Instance;
        int baseRoll = stats != null
            ? stats.RollBulletDamage(_forceCrit, _damageMultiplier)
            : Mathf.RoundToInt(damage * _damageMultiplier);

        bool hitTarget = false;

        EnemyAI enemy = collision.gameObject.GetComponentInParent<EnemyAI>();
        if (enemy != null)
        {
            int finalDamage = ApplyExecutionerBonus(baseRoll, enemy.health, enemy.maxHealth);
            enemy.TakeDamage(finalDamage);
            hitTarget = true;
        }

        BossAI boss = collision.gameObject.GetComponentInParent<BossAI>();
        if (boss != null)
        {
            int finalDamage = ApplyExecutionerBonus(baseRoll, boss.currentHealth, boss.maxHealth);
            boss.TakeDamage(finalDamage);
            hitTarget = true;
        }

        if (hitTarget && stats != null)
        {
            stats.TriggerOnShotHit();
        }

        Destroy(gameObject);
    }

    private int ApplyExecutionerBonus(int baseDamage, int targetHealth, int targetMaxHealth)
    {
        StatsManager stats = StatsManager.Instance;
        if (stats == null || !stats.HasExecutioner || targetMaxHealth <= 0) return baseDamage;

        float healthRatio = (float)targetHealth / targetMaxHealth;
        if (healthRatio <= stats.ExecutionerThreshold)
        {
            return Mathf.RoundToInt(baseDamage * stats.ExecutionerBonusMultiplier);
        }

        return baseDamage;
    }
}