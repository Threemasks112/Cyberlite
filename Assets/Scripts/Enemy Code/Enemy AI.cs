using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class EnemyAI : MonoBehaviour
{
    public NavMeshAgent agent;
    public Transform player;
    public LayerMask whatIsGround, whatIsPlayer;
    public Animator animator;
    public GameObject Upgradeshard;

    public int health = 100;
    [HideInInspector] public int maxHealth = 100;
    public int attackDamage = 10;

    [Header("Movement Speeds")]
    public float walkSpeed = 2f;
    public float runSpeed = 5f;
    public float lungeSpeed = 8f;

    [Header("Hit & Death Feedback")]
    [ColorUsage(true, true)]
    [SerializeField] private Color _hitFlashColor = new Color(3f, 0.15f, 0.15f, 1f);
    [SerializeField] private float _hitFlashDuration = 0.12f;
    [SerializeField] private float _deathDestroyDelay = 3.0f;

    // Patroling
    public Vector3 walkPoint;
    bool walkPointSet;
    public float walkPointRange = 10f;
    public float idleTime = 2f;
    [SerializeField] private float maxPatrolLegTime = 5f;
    [SerializeField] private float stuckSpeedThreshold = 0.25f;
    [SerializeField] private float stuckGraceTime = 0.75f;

    private float idleTimer;
    private bool isIdling = false;
    private float patrolLegTimer;
    private float stuckTimer;

    // Attacking
    public float timeBetweenAttacks = 2f;
    bool alreadyAttacked;
    private bool isAttackingCommit = false;

    // States
    public float sightRange = 15f;
    public float attackRange = 2.5f;
    public bool playerInSightRange, playerInAttackRange;
    private bool isDead = false;

    private PlayerHealth _playerHealth;
    private Renderer[] _renderers;
    private MaterialPropertyBlock _propBlock;
    private Coroutine _hitFlashCoroutine;

    private void Awake()
    {
        StatsManager stats = StatsManager.Instance;
        if (stats != null && GameModeState.IsEndlessMode)
        {
            health = Mathf.Max(1, Mathf.RoundToInt(health * stats.GetEnemyHealthMultiplier()));
            attackDamage = Mathf.Max(1, Mathf.RoundToInt(attackDamage * stats.GetEnemyDamageMultiplier()));

            float speedMult = stats.GetEnemySpeedMultiplier();
            walkSpeed *= speedMult;
            runSpeed *= speedMult;
            lungeSpeed *= speedMult;
        }

        maxHealth = Mathf.Max(1, health);

        if (player == null)
        {
            GameObject playerObj = GameObject.Find("Player");
            if (playerObj == null)
                playerObj = GameObject.FindWithTag("Player");

            if (playerObj != null)
                player = playerObj.transform;
        }

        if (player != null)
        {
            _playerHealth = player.GetComponent<PlayerHealth>();
        }

        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        _renderers = GetComponentsInChildren<Renderer>();
        _propBlock = new MaterialPropertyBlock();
    }

    private void Update()
    {
        if (isDead || player == null) return;

        if (_playerHealth != null && _playerHealth.IsDead)
        {
            StopOnPlayerDeath();
            return;
        }

        if (isAttackingCommit) return;

        Vector3 enemyPos = transform.position;
        Vector3 playerPos = player.position;
        enemyPos.y = 0;
        playerPos.y = 0;

        float flatDistance = Vector3.Distance(enemyPos, playerPos);
        playerInSightRange = flatDistance <= sightRange;
        playerInAttackRange = flatDistance <= attackRange;

        if (!playerInSightRange && !playerInAttackRange) Patroling();
        if (playerInSightRange && !playerInAttackRange) ChasePlayer();
        if (playerInAttackRange && playerInSightRange) AttackPlayer();
    }

    private void StopOnPlayerDeath()
    {
        if (isAttackingCommit)
        {
            isAttackingCommit = false;
            CancelInvoke(nameof(StopLungeMovement));
            CancelInvoke(nameof(UnlockAttackCommitment));
        }

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        if (animator != null)
        {
            animator.ResetTrigger("Attack");
            animator.SetFloat("Speed", 0f);
        }
    }

    private void Patroling()
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;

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

        if (!walkPointSet)
        {
            SearchWalkPoint();
            if (!walkPointSet)
            {
                // Couldn't find a valid NavMesh point yet; idle briefly instead of walking into a wall
                isIdling = true;
                idleTimer = 0.5f;
                return;
            }
        }

        // Wait until NavMesh path finishes calculating
        if (agent.pathPending) return;

        // Abort immediately if the path doesn't fully reach walkPoint
        if (agent.pathStatus != NavMeshPathStatus.PathComplete)
        {
            walkPointSet = false;
            return;
        }

        // Track stuck / timeout so an agent never pushes against a wall forever
        patrolLegTimer += Time.deltaTime;
        if (agent.velocity.sqrMagnitude < stuckSpeedThreshold * stuckSpeedThreshold)
            stuckTimer += Time.deltaTime;
        else
            stuckTimer = 0f;

        if (stuckTimer >= stuckGraceTime || patrolLegTimer >= maxPatrolLegTime)
        {
            walkPointSet = false;
            isIdling = true;
            idleTimer = idleTime * 0.5f;
            return;
        }

        // Arrived at walkPoint
        if (agent.remainingDistance <= Mathf.Max(agent.stoppingDistance, 0.6f))
        {
            walkPointSet = false;
            isIdling = true;
            idleTimer = idleTime;
        }
    }

    private void SearchWalkPoint()
    {
        NavMeshPath testPath = new NavMeshPath();

        // Try up to 12 random candidates on the NavMesh
        for (int i = 0; i < 12; i++)
        {
            Vector2 circle = Random.insideUnitCircle * walkPointRange;
            Vector3 candidate = new Vector3(
                transform.position.x + circle.x,
                transform.position.y,
                transform.position.z + circle.y
            );

            // 1. Snap candidate strictly onto the baked NavMesh
            if (!NavMesh.SamplePosition(candidate, out NavMeshHit navHit, 2.5f, NavMesh.AllAreas))
                continue;

            // Skip points practically on top of the enemy
            if ((navHit.position - transform.position).sqrMagnitude < 2.25f)
                continue;

            // 2. Pull the point slightly inward if it sits right on a NavMesh wall/edge
            Vector3 finalTarget = navHit.position;
            if (NavMesh.FindClosestEdge(finalTarget, out NavMeshHit edgeHit, NavMesh.AllAreas))
            {
                float minWallMargin = agent.radius + 0.35f;
                if (edgeHit.distance < minWallMargin)
                {
                    Vector3 awayFromWall = (finalTarget - edgeHit.position).normalized;
                    Vector3 nudged = finalTarget + awayFromWall * (minWallMargin - edgeHit.distance);
                    if (NavMesh.SamplePosition(nudged, out NavMeshHit nudgedHit, 1.5f, NavMesh.AllAreas))
                        finalTarget = nudgedHit.position;
                }
            }

            // 3. Verify a complete, unobstructed path exists before committing
            if (agent.CalculatePath(finalTarget, testPath) && testPath.status == NavMeshPathStatus.PathComplete)
            {
                walkPoint = finalTarget;
                walkPointSet = true;
                patrolLegTimer = 0f;
                stuckTimer = 0f;
                agent.SetDestination(walkPoint);
                return;
            }
        }

        walkPointSet = false;
    }

    private void ChasePlayer()
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;

        isIdling = false;
        agent.isStopped = false;
        agent.speed = runSpeed;

        // Sample nearest reachable NavMesh point if player is standing tight against a console/stage edge
        Vector3 destination = player.position;
        if (NavMesh.SamplePosition(player.position, out NavMeshHit navHit, 4.0f, NavMesh.AllAreas))
        {
            destination = navHit.position;
        }

        agent.SetDestination(destination);

        // If the agent has reached the closest NavMesh ledge next to the player, stop running in place and face/attack
        bool blockedAtLedge = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.25f && agent.velocity.sqrMagnitude < 0.05f;
        if (blockedAtLedge)
        {
            Vector3 lookTarget = new Vector3(player.position.x, transform.position.y, player.position.z);
            transform.LookAt(lookTarget);

            if (animator != null)
            {
                animator.ResetTrigger("Attack");
                animator.SetFloat("Speed", 0f);
            }

            if (Vector3.Distance(new Vector3(transform.position.x, 0f, transform.position.z), new Vector3(player.position.x, 0f, player.position.z)) <= attackRange + 0.8f)
            {
                AttackPlayer();
            }
            return;
        }

        if (animator != null)
        {
            animator.ResetTrigger("Attack");
            animator.SetFloat("Speed", agent.velocity.magnitude);
        }
    }

    private void AttackPlayer()
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;

        isIdling = false;

        Vector3 lookTarget = new Vector3(player.position.x, transform.position.y, player.position.z);
        transform.LookAt(lookTarget);

        if (!alreadyAttacked)
        {
            if (animator != null)
            {
                animator.SetTrigger("Attack");
            }

            alreadyAttacked = true;
            isAttackingCommit = true;

            agent.isStopped = false;
            agent.speed = lungeSpeed;
            agent.SetDestination(player.position);

            Invoke(nameof(StopLungeMovement), 0.35f);
            Invoke(nameof(UnlockAttackCommitment), 0.7f);
            Invoke(nameof(ResetAttack), timeBetweenAttacks);
        }
    }

    private void StopLungeMovement()
    {
        if (isDead) return;

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        if (animator != null)
        {
            animator.SetFloat("Speed", 0f);
        }
    }

    private void UnlockAttackCommitment()
    {
        isAttackingCommit = false;
    }

    private void ResetAttack()
    {
        alreadyAttacked = false;
    }

    public void ApplyDamage()
    {
        if (isDead || player == null) return;
        if (_playerHealth != null && _playerHealth.IsDead) return;

        if (Vector3.Distance(transform.position, player.position) <= attackRange + 1.2f)
        {
            if (_playerHealth != null)
            {
                _playerHealth.TakeDamage(attackDamage);
            }
        }
    }

    public void TakeDamage(int damage)
    {
        if (isDead) return;

        health -= damage;

        if (_hitFlashCoroutine != null) StopCoroutine(_hitFlashCoroutine);
        _hitFlashCoroutine = StartCoroutine(HitFlashRoutine());

        if (health <= 0)
        {
            Die();
        }
    }

    private IEnumerator HitFlashRoutine()
    {
        if (_renderers == null || _renderers.Length == 0) yield break;

        _propBlock.SetColor("_BaseColor", _hitFlashColor);
        _propBlock.SetColor("_Color", _hitFlashColor);
        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i] != null) _renderers[i].SetPropertyBlock(_propBlock);
        }

        yield return new WaitForSeconds(_hitFlashDuration);

        _propBlock.Clear();
        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i] != null) _renderers[i].SetPropertyBlock(_propBlock);
        }
    }

    private void Die()
    {
        isDead = true;
        isAttackingCommit = false;
        CancelInvoke();

        if (agent != null && agent.enabled)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            agent.enabled = false;
        }

        foreach (Collider col in GetComponentsInChildren<Collider>())
        {
            col.enabled = false;
        }

        if (animator != null)
        {
            animator.SetFloat("Speed", 0f);
            animator.ResetTrigger("Attack");
            animator.SetTrigger("Die");
        }

        if (GameMaster.Instance != null)
        {
            GameMaster.Instance.RegisterDeadEnemy();
        }

        if (Upgradeshard != null)
        {
            Instantiate(Upgradeshard, transform.position, Upgradeshard.transform.rotation);

            StatsManager stats = StatsManager.Instance;
            float bonusChance = 0f;
            if (stats != null && stats.HasScavenger) bonusChance += stats.ScavengerExtraShardChance;
            if (GameModeState.IsEndlessMode && GameModeState.ActiveModifier == LoopModifierType.RichShards) bonusChance += 0.35f;

            if (bonusChance > 0f && Random.value < bonusChance)
            {
                Vector3 offset = new Vector3(Random.Range(-0.7f, 0.7f), 0f, Random.Range(-0.7f, 0.7f));
                Instantiate(Upgradeshard, transform.position + offset, Upgradeshard.transform.rotation);
            }
        }

        Destroy(gameObject, _deathDestroyDelay);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sightRange);
    }
}