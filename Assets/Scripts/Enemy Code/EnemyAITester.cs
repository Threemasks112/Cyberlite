using UnityEngine;

public class EnemyAITester : MonoBehaviour
{
    public float enemySpeed = 3f;
    private Transform player;

    
    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
    }

    
    void Update()
    {
        if (player == null) return;

        transform.LookAt(player);

        Vector3 direction = (player.position - transform.position).normalized;
        transform.position += direction * enemySpeed * Time.deltaTime;

    }
}