using UnityEngine;
using UnityEngine.AI;

public class EnemyAI : MonoBehaviour
{
    public NavMeshAgent agent;
    public Transform player;
    public LayerMask whatIsGround, whatIsPlayer;
    public Animator animator;

    public int health = 100;
    public int attackDamage = 10;

    [Header("Movement Speeds")]
    public float walkSpeed = 2f;
    public float runSpeed = 5f;
    public float lungeSpeed = 8f; // Extra forward momentum speed during punch windup!

    // Patroling
    public Vector3 walkPoint;
    bool walkPointSet;
    public float walkPointRange = 10f;
    public float idleTime = 2f;
    private float idleTimer;
    private bool isIdling = false;

    // Attacking
    public float timeBetweenAttacks = 2f;
    bool alreadyAttacked;
    private bool isAttackingCommit = false;

    // States
    public float sightRange = 15f;
    public float attackRange = 2.5f;
    public bool playerInSightRange, playerInAttackRange;

    private void Awake()
    {
        if (player == null)
        {
            GameObject playerObj = GameObject.Find("Player");
            if (playerObj != null)
            {
                player = playerObj.transform;
            }
        }

        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
    }

    private void Update()
    {
        if (player == null) return;

        // If currently committing to an active punch windup/lunge, do not interrupt
        if (isAttackingCommit) return;

        Vector3 enemyPos = transform.position;
        Vector3 playerPos = player.position;
        enemyPos.y = 0;
        playerPos.y = 0;

        playerInSightRange = Vector3.Distance(enemyPos, playerPos) <= sightRange;
        playerInAttackRange = Vector3.Distance(enemyPos, playerPos) <= attackRange;

        if (!playerInSightRange && !playerInAttackRange) Patroling();
        if (playerInSightRange && !playerInAttackRange) ChasePlayer();
        if (playerInAttackRange && playerInSightRange) AttackPlayer();
    }

    private void Patroling()
    {
        if (isIdling)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;

            if (animator != null)
            {
                animator.ResetTrigger("Attack");
                animator.SetFloat("Speed", 0f);
            }

            idleTimer -= Time.deltaTime;
            if (idleTimer <= 0f)
            {
                isIdling = false;
                agent.isStopped = false;
            }
            return;
        }

        agent.isStopped = false;
        agent.speed = walkSpeed;

        if (animator != null)
        {
            animator.ResetTrigger("Attack");
            animator.SetFloat("Speed", walkSpeed);
        }

        if (!walkPointSet) SearchWalkPoint();

        if (walkPointSet)
            agent.SetDestination(walkPoint);

        Vector3 distanceToWalkPoint = transform.position - walkPoint;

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
        isIdling = false;
        agent.isStopped = false;
        agent.speed = runSpeed;

        if (animator != null)
        {
            animator.ResetTrigger("Attack");
            animator.SetFloat("Speed", runSpeed);
        }

        agent.SetDestination(player.position);
    }

    private void AttackPlayer()
    {
        isIdling = false;

        // Smoothly face the player
        Vector3 lookTarget = new Vector3(player.position.x, transform.position.y, player.position.z);
        transform.LookAt(lookTarget);

        if (!alreadyAttacked)
        {
            // 1. Play Trigger
            if (animator != null)
            {
                animator.SetTrigger("Attack");
            }

            alreadyAttacked = true;
            isAttackingCommit = true;

            // 2. Perform forward Lunge momentum while swinging fist
            agent.isStopped = false;
            agent.speed = lungeSpeed;
            agent.SetDestination(player.position);

            // 3. Stop movement right before impact (0.35s in, right before Frame 38)
            Invoke(nameof(StopLungeMovement), 0.35f);

            // 4. Reset commitment and attack availability
            Invoke(nameof(UnlockAttackCommitment), 0.7f);
            Invoke(nameof(ResetAttack), timeBetweenAttacks);
        }
    }

    private void StopLungeMovement()
    {
        // Lock feet in place right before damage frame hits
        agent.isStopped = true;
        agent.velocity = Vector3.zero;

        if (animator != null)
        {
            animator.SetFloat("Speed", 0f);
        }
    }

    private void UnlockAttackCommitment()
    {
        isAttackingCommit = false;
    }

    // MISSING METHOD ADDED HERE:
    private void ResetAttack()
    {
        alreadyAttacked = false;
    }

    // Called automatically by Animation Event on Frame 38!
    public void ApplyDamage()
    {
        if (player == null) return;

        // Give a +1.2f distance buffer on hit frame so even a sprinting player gets caught by the hit
        if (Vector3.Distance(transform.position, player.position) <= attackRange + 1.2f)
        {
            PlayerHealth playerHealth = player.GetComponent<PlayerHealth>();
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(attackDamage);
                Debug.Log("Punch hit landed at Frame 38!");
            }
        }
    }

    public void TakeDamage(int damage)
    {
        health -= damage;

        if (health <= 0) Invoke(nameof(DestroyEnemy), 0.5f);
    }

    private void DestroyEnemy()
    {
        // Tell the GameMaster this enemy is dead before destroying the object
        if (GameMaster.Instance != null)
        {
            GameMaster.Instance.RegisterDeadEnemy();

            // Optional: Give the player XP for the kill here too!
            // GameMaster.Instance.AddXP(1); 
        }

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