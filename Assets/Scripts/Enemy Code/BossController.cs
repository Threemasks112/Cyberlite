using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(NavMeshAgent))]
public class BossController : MonoBehaviour
{
    public enum BossState
    {
        Idle
        // We will add Chase, Attack, Staggered, etc. here next
    }

    [Header("State")]
    [SerializeField] private BossState currentState = BossState.Idle;

    [Header("Target")]
    [SerializeField] private Transform playerTarget;

    private Animator animator;
    private NavMeshAgent agent;

    // Cache Animator parameter hashes for better performance
    private static readonly int SpeedHash = Animator.StringToHash("Speed");

    private void Awake()
    {
        animator = GetComponent<Animator>();
        agent = GetComponent<NavMeshAgent>();
    }

    private void Start()
    {
        // Auto-find the player by tag if not assigned in the Inspector
        if (playerTarget == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerTarget = playerObj.transform;
            }
        }

        EnterState(BossState.Idle);
    }

    private void Update()
    {
        switch (currentState)
        {
            case BossState.Idle:
                HandleIdleState();
                break;
        }
    }

    public void EnterState(BossState newState)
    {
        currentState = newState;

        switch (currentState)
        {
            case BossState.Idle:
                agent.isStopped = true;
                animator.SetFloat(SpeedHash, 0f);
                break;
        }
    }

    private void HandleIdleState()
    {
        // Idle logic goes here (e.g., checking aggro range to wake up the boss)
    }
}