using UnityEngine;
using UnityEngine.AI;

public class EnemyAI : MonoBehaviour
{
    public GameObject itemDrop;
    
    public NavMeshAgent agent;
    public Transform player;
    public LayerMask whatIsGround, whatIsPlayer;
    public Animator animator;

    public int health = 100;

    [Header("Movement Speeds")]
    public float walkSpeed = 2f;
    public float runSpeed = 5f;

    // Patroling
    public Vector3 walkPoint;
    bool walkPointSet;
    public float walkPointRange;
    public float idleTime = 2f; // Time to wait (Idle) at each patrol point
    private float idleTimer;
    private bool isIdling = false;

    // Attacking
    public float timeBetweenAttacks;
    bool alreadyAttacked;

    // States
    public float sightRange, attackRange;
    public bool playerInSightRange, playerInAttackRange;

    // Drop Chance 50 precent per kill
    float XpOrbDropChance = 1f;

    private void Awake()
    {
        player = GameObject.Find("Player").transform;
        agent = GetComponent<NavMeshAgent>();

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
    }

    private void Update()
    {
        // Check for sight and attack range
        playerInSightRange = Physics.CheckSphere(transform.position, sightRange, whatIsPlayer);
        playerInAttackRange = Physics.CheckSphere(transform.position, attackRange, whatIsPlayer);

        if (!playerInSightRange && !playerInAttackRange) Patroling();
        if (playerInSightRange && !playerInAttackRange) ChasePlayer();
        if (playerInAttackRange && playerInSightRange) AttackPlayer();
    }

    private void Patroling()
    {
        // If enemy is currently idling at a walk point
        if (isIdling)
        {
            agent.speed = 0f;
            agent.SetDestination(transform.position);

            // Set animator speed to 0 (Idle animation)
            if (animator != null) animator.SetFloat("Speed", 0f);

            idleTimer -= Time.deltaTime;
            if (idleTimer <= 0f)
            {
                isIdling = false;
            }
            return;
        }

        // Set agent speed to walking
        agent.speed = walkSpeed;

        // Set animator speed to walking threshold
        if (animator != null)
        {
            animator.SetFloat("Speed", walkSpeed);
        }

        if (!walkPointSet) SearchWalkPoint();

        if (walkPointSet)
            agent.SetDestination(walkPoint);

        Vector3 distanceToWalkPoint = transform.position - walkPoint;

        // Walkpoint reached, start idling
        if (distanceToWalkPoint.magnitude < 1f)
        {
            walkPointSet = false;
            isIdling = true;
            idleTimer = idleTime;
        }
    }

    private void SearchWalkPoint()
    {
        float randomZ = Random.Range(-walkPointRange, walkPointRange);
        float randomX = Random.Range(-walkPointRange, walkPointRange);

        walkPoint = new Vector3(transform.position.x + randomX, transform.position.y, transform.position.z + randomZ);

        if (Physics.Raycast(walkPoint, -transform.up, 2f, whatIsGround))
            walkPointSet = true;
    }

    private void ChasePlayer()
    {
        // Cancel idling if player is spotted
        isIdling = false;

        // Set agent speed to running
        agent.speed = runSpeed;

        // Set animator speed to running threshold
        if (animator != null)
        {
            animator.SetFloat("Speed", runSpeed);
        }

        agent.SetDestination(player.position);
    }

    private void AttackPlayer()
    {
        // Stop moving and idling during attack
        isIdling = false;
        agent.SetDestination(transform.position);
        transform.LookAt(player);

        // Set animator speed to 0 (Idle animation while attacking/facing player)
        if (animator != null)
        {
            animator.SetFloat("Speed", 0f);
        }

        if (!alreadyAttacked)
        {
            Debug.Log("Enemy Attacks");
            alreadyAttacked = true;
            Invoke(nameof(ResetAttack), timeBetweenAttacks);
        }
    }

    private void ResetAttack()
    {
        alreadyAttacked = false;
    }

    public void TakeDamage(int damage)
    {
        health -= damage;

        if (health <= 0) Invoke(nameof(DestroyEnemy), 0.5f);
    }

    private void DestroyEnemy()
    {

        if(Random.value <= XpOrbDropChance)
        {
            Instantiate(itemDrop, transform.position, Quaternion.identity);
        }

        GameMaster.Instance.RegisterDeadEnemy();

        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sightRange);
    }
}