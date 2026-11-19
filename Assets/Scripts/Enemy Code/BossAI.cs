using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

[RequireComponent(typeof(NavMeshAgent))]
public class BossAI : MonoBehaviour
{
    // The victory screen listens for this
    public static event System.Action BossDefeated;

    public enum BossState { Idle, Chasing, Attacking, Charging, Leaping, Sandevistan, Dead }

    [Header("References")]
    public NavMeshAgent agent;
    public Transform player;
    public Animator animator;
    [SerializeField] private LayerMask _groundLayer;

    [Header("Health & Phase 2")]
    public int maxHealth = 1200;
    public int currentHealth;
    [Range(0.1f, 0.9f)] public float phase2HealthPercent = 0.5f;
    private bool _isPhase2 = false;

    [Header("Movement Speeds")]
    public float walkSpeed = 3.8f;
    public float chargeSpeed = 16.0f;

    [Header("Distance Thresholds")]
    public float closeRange = 3.8f;
    public float chargeMinRange = 4.5f;
    public float chargeMaxRange = 11.5f;
    public float jumpMinRange = 9.0f;

    [Header("Close Melee & Knockback")]
    public int meleeDamage = 20;
    public float meleeRadius = 3.6f;
    public float meleeKnockbackForce = 10f;
    public float meleeCooldown = 1.6f;

    [Header("Bull-Rush Charge (Pit Hazard)")]
    public int chargeDamage = 25;
    public float chargeTelegraphTime = 0.85f;
    public float chargeDuration = 0.75f;
    public float chargeHitRadius = 2.0f;
    public float chargeKnockbackDistance = 7.5f;
    public float chargeCooldown = 6.0f;

    [Header("Jump Slam AoE")]
    public int slamDamage = 30;
    public float slamAoERadius = 5.0f;
    public float jumpDuration = 0.95f;
    public float jumpArcHeight = 5.5f;
    public float jumpCooldown = 8.0f;

    [Header("Boss Sandevistan")]
    public float sandyStalkDuration = 2.2f;
    public float sandyDodgeWindow = 1.6f;
    public float sandyPlayerSlowMultiplier = 0.5f;
    public int sandyFinisherDamage = 35;
    public float sandyFinisherRadius = 5.2f;
    public float sandyCooldown = 14.0f;
    [SerializeField] private GameObject _bossSandyScreenTint;
    [SerializeField] private float _sandyTintMaxAlpha = 0.35f;
    [SerializeField] private float _sandyTintFadeOut = 0.35f;
    [ColorUsage(true, true)]
    [SerializeField] private Color _sandyBodyGlowColor = new Color(2.5f, 0.08f, 0.25f, 1f);

    [Header("Visuals & Telegraphing")]
    [ColorUsage(true, true)]
    [SerializeField] private Color _hitFlashColor = new Color(3f, 0.15f, 0.15f, 1f);
    [ColorUsage(true, true)]
    [SerializeField] private Color _telegraphColor = new Color(4f, 0.25f, 0.05f, 1f);
    [SerializeField] private Material _telegraphRingMaterial;
    [SerializeField] private Material _blackwallMaterial;

    private BossState _state = BossState.Idle;
    private PlayerHealth _playerHealth;
    private PlayerController _playerController;
    private CharacterController _playerCC;
    private DashGhost _dashGhost;

    private float _meleeTimer;
    private float _chargeTimer;
    private float _jumpTimer;
    private float _sandyTimer;

    private Renderer[] _renderers;
    private MaterialPropertyBlock _propBlock;
    private Coroutine _flashRoutine;
    private Coroutine _sandyTintFadeRoutine;
    private bool _chargeHitDealt;
    private bool _isSandyGlowing;

    private void Awake()
    {
        currentHealth = maxHealth;

        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        _dashGhost = GetComponent<DashGhost>();

        if (agent != null)
        {
            agent.updateRotation = false;
        }

        if (player == null)
        {
            GameObject p = GameObject.Find("Player");
            if (p == null) p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        if (player != null)
        {
            _playerHealth = player.GetComponent<PlayerHealth>();
            _playerController = player.GetComponent<PlayerController>();
            _playerCC = player.GetComponent<CharacterController>();
        }

        _renderers = GetComponentsInChildren<Renderer>();
        _propBlock = new MaterialPropertyBlock();

        _chargeTimer = 2.5f;
        _jumpTimer = 4.0f;
        _sandyTimer = 7.0f;
    }

    private void Update()
    {
        if (_state == BossState.Dead || player == null) return;

        if (_playerHealth != null && _playerHealth.IsDead)
        {
            StopAllActions();
            return;
        }

        float cdRate = _isPhase2 ? 1.35f : 1f;
        if (_meleeTimer > 0f) _meleeTimer -= Time.deltaTime * cdRate;
        if (_chargeTimer > 0f) _chargeTimer -= Time.deltaTime * cdRate;
        if (_jumpTimer > 0f) _jumpTimer -= Time.deltaTime * cdRate;
        if (_sandyTimer > 0f) _sandyTimer -= Time.deltaTime * cdRate;

        // Continuously sync walk animation speed when chasing or idling
        if (_state == BossState.Chasing || _state == BossState.Idle)
        {
            float currentMoveSpeed = (agent != null && agent.enabled && !agent.isStopped) ? agent.velocity.magnitude : 0f;
            SetMoveAnim(currentMoveSpeed);
        }

        if (_state != BossState.Chasing && _state != BossState.Idle) return;

        float dist = FlatDistance(transform.position, player.position);

        // Priority 1: Boss Sandevistan
        if (_sandyTimer <= 0f && dist <= 13f)
        {
            StartCoroutine(SandevistanRoutine());
            return;
        }

        // Priority 2: Long-Range Leap Slam AoE
        if (_jumpTimer <= 0f && dist >= jumpMinRange)
        {
            StartCoroutine(JumpSlamRoutine());
            return;
        }

        // Priority 3: Mid-Range Bull-Rush Charge (knocks player toward lava pits)
        if (_chargeTimer <= 0f && dist >= chargeMinRange && dist <= chargeMaxRange)
        {
            StartCoroutine(BullRushChargeRoutine());
            return;
        }

        // Priority 4: Close-Range Punch / Swipe Combo
        if (dist <= closeRange)
        {
            if (_meleeTimer <= 0f)
            {
                StartCoroutine(CloseMeleeRoutine());
            }
            else
            {
                HaltAgent();
                FaceTarget(player.position, 10f);
            }
            return;
        }

        ChasePlayer();
    }

    private void ChasePlayer()
    {
        _state = BossState.Chasing;
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = false;
            float targetSpeed = _isPhase2 ? walkSpeed * 1.25f : walkSpeed;
            agent.speed = targetSpeed;
            agent.SetDestination(player.position);

            Vector3 steerTarget = agent.hasPath ? agent.steeringTarget : player.position;
            FaceTarget(steerTarget, 12f);

            SetMoveAnim(Mathf.Max(agent.velocity.magnitude, targetSpeed));
        }
    }

    // =========================================================
    // 1. CLOSE RANGE: PUNCH & KNOCKBACK SWIPE
    // =========================================================
    private IEnumerator CloseMeleeRoutine()
    {
        _state = BossState.Attacking;
        _meleeTimer = meleeCooldown;
        HaltAgent();

        bool useHeavySwipe = Random.value > 0.45f;

        float turnWindow = 0.12f;
        float tElapsed = 0f;
        while (tElapsed < turnWindow && _state != BossState.Dead)
        {
            FaceTarget(player.position, 22f);
            tElapsed += Time.deltaTime;
            yield return null;
        }

        TriggerBossAnim(useHeavySwipe ? "Swipe" : "Punch");

        yield return new WaitForSeconds(0.45f);

        if (_state != BossState.Dead && FlatDistance(transform.position, player.position) <= meleeRadius)
        {
            DealDamageToPlayer(meleeDamage);
            if (useHeavySwipe)
            {
                ApplyKnockbackToPlayer((player.position - transform.position).normalized, meleeKnockbackForce);
            }
        }

        yield return WaitForAttackAnimEnd(0.35f);

        if (_state != BossState.Dead)
        {
            ResetAllTriggers();
            _state = BossState.Chasing;
        }
    }

    // =========================================================
    // 2. MID RANGE: BULL-RUSH CHARGE (PUSHES TOWARD PITS)
    // =========================================================
    private IEnumerator BullRushChargeRoutine()
    {
        _state = BossState.Charging;
        _chargeTimer = chargeCooldown;
        _chargeHitDealt = false;
        HaltAgent();

        TriggerBossAnim("Roar");

        Vector3 chargeDir = (player.position - transform.position);
        chargeDir.y = 0f;
        chargeDir.Normalize();
        transform.rotation = Quaternion.LookRotation(chargeDir);

        GameObject laneTelegraph = CreateLineTelegraph(
            transform.position + Vector3.up * 0.08f,
            transform.position + chargeDir * (chargeSpeed * chargeDuration) + Vector3.up * 0.08f,
            chargeHitRadius * 1.6f
        );

        yield return new WaitForSeconds(chargeTelegraphTime);
        if (laneTelegraph != null) Destroy(laneTelegraph);
        if (_state == BossState.Dead) yield break;

        if (agent != null) agent.enabled = false;
        ResetAllTriggers();
        SetMoveAnim(walkSpeed);

        float elapsed = 0f;
        while (elapsed < chargeDuration && _state != BossState.Dead)
        {
            float step = chargeSpeed * (_isPhase2 ? 1.2f : 1f) * Time.deltaTime;

            if (Physics.Raycast(transform.position + Vector3.up * 1f, chargeDir, step + 1.2f, _groundLayer))
                break;

            transform.position += chargeDir * step;

            if (!_chargeHitDealt && FlatDistance(transform.position, player.position) <= chargeHitRadius)
            {
                _chargeHitDealt = true;
                DealDamageToPlayer(chargeDamage);
                ApplyKnockbackToPlayer(chargeDir, chargeKnockbackDistance);
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        ReenableAgent();
        SetMoveAnim(0f);
        yield return new WaitForSeconds(0.25f);
        if (_state != BossState.Dead)
        {
            ResetAllTriggers();
            _state = BossState.Chasing;
        }
    }

    // =========================================================
    // 3. LONG RANGE: SEISMIC LEAP SLAM (AoE RING)
    // =========================================================
    private IEnumerator JumpSlamRoutine()
    {
        _state = BossState.Leaping;
        _jumpTimer = jumpCooldown;
        HaltAgent();

        Vector3 startPos = transform.position;
        Vector3 targetPos = player.position;
        if (NavMesh.SamplePosition(targetPos, out NavMeshHit hit, 5f, NavMesh.AllAreas))
        {
            targetPos = hit.position;
        }

        Vector3 jumpDir = targetPos - startPos;
        jumpDir.y = 0f;
        if (jumpDir.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(jumpDir);
        }

        TriggerBossAnim("JumpAttack");

        GameObject ringObj = CreateCircleTelegraph(targetPos + Vector3.up * 0.08f, slamAoERadius);

        if (agent != null) agent.enabled = false;

        float elapsed = 0f;
        while (elapsed < jumpDuration && _state != BossState.Dead)
        {
            float t = elapsed / jumpDuration;
            Vector3 pos = Vector3.Lerp(startPos, targetPos, t);
            pos.y += Mathf.Sin(t * Mathf.PI) * jumpArcHeight;
            transform.position = pos;

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (ringObj != null) Destroy(ringObj);
        if (_state == BossState.Dead) yield break;

        transform.position = targetPos;
        ReenableAgent();
        HaltAgent();

        SpawnExpandingShockwave(targetPos + Vector3.up * 0.1f, slamAoERadius);
        if (FlatDistance(transform.position, player.position) <= slamAoERadius)
        {
            DealDamageToPlayer(slamDamage);
            ApplyKnockbackToPlayer((player.position - transform.position).normalized, 6f);
        }

        // Wait until the JumpAttack stand-up recovery actually finishes, then chase immediately
        yield return WaitForAttackAnimEnd(0.4f);

        if (_state != BossState.Dead)
        {
            ResetAllTriggers();
            _state = BossState.Chasing;
        }
    }

    // =========================================================
    // 4. SIGNATURE: BOSS SANDEVISTAN -> 1.6s DODGE WINDOW -> AoE
    // =========================================================
    private IEnumerator SandevistanRoutine()
    {
        _state = BossState.Sandevistan;
        _sandyTimer = sandyCooldown;
        HaltAgent();

        TriggerBossAnim("Flex");
        SetBossSandyGlow(true);
        EnableBossSandyTint();
        StartCoroutine(AnimateSandyActivationWave());

        if (_playerController != null) _playerController.SetBossSandevistanDebuff(true, sandyPlayerSlowMultiplier);

        if (_dashGhost != null)
        {
            _dashGhost.SpawnGhosts(gameObject, sandyStalkDuration + 0.45f);
        }

        yield return new WaitForSeconds(0.45f);

        ReenableAgent();
        ResetAllTriggers();
        float stalkElapsed = 0f;
        while (stalkElapsed < sandyStalkDuration && _state != BossState.Dead)
        {
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = false;
                agent.speed = walkSpeed * 1.45f;
                agent.SetDestination(player.position);

                Vector3 steerTarget = agent.hasPath ? agent.steeringTarget : player.position;
                FaceTarget(steerTarget, 12f);
                SetMoveAnim(walkSpeed);
            }

            if (FlatDistance(transform.position, player.position) <= 2.6f)
                break;

            stalkElapsed += Time.deltaTime;
            yield return null;
        }

        HaltAgent();
        SetBossSandyGlow(false);
        DisableBossSandyTint();
        if (_playerController != null) _playerController.SetBossSandevistanDebuff(false);

        float pivotElapsed = 0f;
        while (pivotElapsed < 0.12f && _state != BossState.Dead)
        {
            FaceTarget(player.position, 22f);
            pivotElapsed += Time.deltaTime;
            yield return null;
        }

        TriggerBossAnim("Swipe");

        GameObject dangerRing = CreateCircleTelegraph(transform.position + Vector3.up * 0.08f, sandyFinisherRadius);

        yield return new WaitForSeconds(sandyDodgeWindow);

        if (dangerRing != null) Destroy(dangerRing);
        if (_state == BossState.Dead) yield break;

        SpawnExpandingShockwave(transform.position + Vector3.up * 0.1f, sandyFinisherRadius);
        if (FlatDistance(transform.position, player.position) <= sandyFinisherRadius)
        {
            DealDamageToPlayer(sandyFinisherDamage);
            ApplyKnockbackToPlayer((player.position - transform.position).normalized, 9f);
        }

        yield return WaitForAttackAnimEnd(0.35f);

        if (_state != BossState.Dead)
        {
            ResetAllTriggers();
            _state = BossState.Chasing;
        }
    }

    private IEnumerator WaitForAttackAnimEnd(float fallbackTime = 0.4f)
    {
        if (animator == null)
        {
            yield return new WaitForSeconds(fallbackTime);
            yield break;
        }

        // Wait one frame so the Animator starts transitioning into the triggered attack state
        yield return null;

        float timeout = 2.0f;
        while (timeout > 0f && _state != BossState.Dead)
        {
            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
            bool inLocomotion = info.IsName("Idle") || info.IsName("Walk");

            // Exit immediately once back in Idle/Walk or once the attack clip reaches 82% (even during exit crossfade)
            if (!animator.IsInTransition(0) && inLocomotion)
                break;
            if (!inLocomotion && info.normalizedTime >= 0.82f)
                break;

            timeout -= Time.deltaTime;
            yield return null;
        }
    }

    private void TriggerBossAnim(string triggerName)
    {
        if (animator == null) return;
        ResetAllTriggers();
        animator.SetTrigger(triggerName);
    }

    private void ResetAllTriggers()
    {
        if (animator == null) return;
        animator.ResetTrigger("Punch");
        animator.ResetTrigger("Swipe");
        animator.ResetTrigger("Roar");
        animator.ResetTrigger("JumpAttack");
        animator.ResetTrigger("Flex");
    }

    private void SetBossSandyGlow(bool active)
    {
        _isSandyGlowing = active;
        if (_renderers == null) return;

        if (active)
        {
            _propBlock.SetColor("_BaseColor", _sandyBodyGlowColor);
            _propBlock.SetColor("_Color", _sandyBodyGlowColor);
            for (int i = 0; i < _renderers.Length; i++)
                if (_renderers[i] != null) _renderers[i].SetPropertyBlock(_propBlock);
        }
        else
        {
            _propBlock.Clear();
            for (int i = 0; i < _renderers.Length; i++)
                if (_renderers[i] != null) _renderers[i].SetPropertyBlock(_propBlock);
        }
    }

    private void EnableBossSandyTint()
    {
        if (_bossSandyScreenTint == null) return;
        if (_sandyTintFadeRoutine != null) StopCoroutine(_sandyTintFadeRoutine);

        _bossSandyScreenTint.SetActive(true);
        Image img = _bossSandyScreenTint.GetComponent<Image>();
        if (img != null)
        {
            Color c = img.color;
            c.a = _sandyTintMaxAlpha;
            img.color = c;
        }
    }

    private void DisableBossSandyTint()
    {
        if (_bossSandyScreenTint == null || !_bossSandyScreenTint.activeSelf) return;
        if (_sandyTintFadeRoutine != null) StopCoroutine(_sandyTintFadeRoutine);
        _sandyTintFadeRoutine = StartCoroutine(FadeOutBossSandyTint());
    }

    private IEnumerator FadeOutBossSandyTint()
    {
        Image img = _bossSandyScreenTint.GetComponent<Image>();
        if (img != null)
        {
            Color startColor = img.color;
            float startAlpha = startColor.a;
            float elapsed = 0f;

            while (elapsed < _sandyTintFadeOut)
            {
                elapsed += Time.unscaledDeltaTime;
                float a = Mathf.Lerp(startAlpha, 0f, elapsed / _sandyTintFadeOut);
                img.color = new Color(startColor.r, startColor.g, startColor.b, a);
                yield return null;
            }

            img.color = new Color(startColor.r, startColor.g, startColor.b, _sandyTintMaxAlpha);
        }

        _bossSandyScreenTint.SetActive(false);
    }

    private IEnumerator AnimateSandyActivationWave()
    {
        GameObject waveObj = new GameObject("BossSandyPulseWave");
        LineRenderer lr = waveObj.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.loop = true;
        lr.positionCount = 48;
        lr.startWidth = 0.25f;
        lr.endWidth = 0.25f;
        lr.material = _telegraphRingMaterial != null ? _telegraphRingMaterial : new Material(Shader.Find("Sprites/Default"));
        lr.startColor = _sandyBodyGlowColor;
        lr.endColor = _sandyBodyGlowColor;

        Vector3 center = transform.position + Vector3.up * 0.15f;
        float duration = 0.45f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            float radius = Mathf.Lerp(1.0f, 13.0f, t);

            Color c = _sandyBodyGlowColor;
            c.a = 1f - t;
            lr.startColor = c;
            lr.endColor = c;

            for (int i = 0; i < 48; i++)
            {
                float angle = i * Mathf.PI * 2f / 48f;
                lr.SetPosition(i, center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
            }

            yield return null;
        }

        Destroy(waveObj);
    }

    // =========================================================
    // DAMAGE, PHASE 2 & KNOCKBACK HELPERS
    // =========================================================
    public void TakeDamage(int damage)
    {
        if (_state == BossState.Dead) return;

        currentHealth -= damage;

        if (_flashRoutine != null) StopCoroutine(_flashRoutine);
        _flashRoutine = StartCoroutine(HitFlashRoutine());

        if (!_isPhase2 && currentHealth <= maxHealth * phase2HealthPercent && currentHealth > 0)
        {
            _isPhase2 = true;
            if (_state == BossState.Chasing || _state == BossState.Idle)
            {
                TriggerBossAnim("Roar");
            }
            if (_blackwallMaterial != null)
            {
                _blackwallMaterial.SetVector("_ScrollSpeed", new Vector4(0.35f, 0.9f, 0f, 0f));
                _blackwallMaterial.SetFloat("_SpikeIntensity", 0.32f);
            }
        }

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        _state = BossState.Dead;
        StopAllCoroutines();

        SetBossSandyGlow(false);
        if (_bossSandyScreenTint != null) _bossSandyScreenTint.SetActive(false);
        if (_playerController != null) _playerController.SetBossSandevistanDebuff(false);

        HaltAgent();
        if (agent != null) agent.enabled = false;

        foreach (Collider col in GetComponentsInChildren<Collider>())
        {
            col.enabled = false;
        }

        if (animator != null)
        {
            ResetAllTriggers();
            SetMoveAnim(0f);
            animator.SetTrigger("Die");
        }

        // Counts the kill and clears the boss room, like a normal enemy
        if (GameMaster.Instance != null) GameMaster.Instance.RegisterDeadEnemy();
        BossDefeated?.Invoke();

        Destroy(gameObject, 4.0f);
    }

    private void DealDamageToPlayer(int dmg)
    {
        if (_playerHealth != null && !_playerHealth.IsDead)
        {
            _playerHealth.TakeDamage(dmg);
        }
    }

    private void ApplyKnockbackToPlayer(Vector3 direction, float distance)
    {
        if (_playerCC == null || !_playerCC.enabled) return;
        direction.y = 0f;
        StartCoroutine(SmoothKnockbackRoutine(direction.normalized, distance, 0.22f));
    }

    private IEnumerator SmoothKnockbackRoutine(Vector3 dir, float totalDist, float duration)
    {
        float elapsed = 0f;
        float speed = totalDist / duration;
        while (elapsed < duration && _playerCC != null && _playerCC.enabled)
        {
            _playerCC.Move(dir * speed * Time.deltaTime);
            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    private void HaltAgent()
    {
        SetMoveAnim(0f);
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
    }

    private void ReenableAgent()
    {
        if (agent != null && !agent.enabled)
        {
            agent.enabled = true;
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            {
                agent.Warp(hit.position);
            }
        }
    }

    private void StopAllActions()
    {
        StopAllCoroutines();
        SetBossSandyGlow(false);
        if (_bossSandyScreenTint != null) _bossSandyScreenTint.SetActive(false);
        if (_playerController != null) _playerController.SetBossSandevistanDebuff(false);
        HaltAgent();
    }

    private void SetMoveAnim(float speed)
    {
        if (animator != null) animator.SetFloat("Speed", speed);
    }

    private void FaceTarget(Vector3 target, float turnSpeed)
    {
        Vector3 dir = target - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), turnSpeed * Time.deltaTime);
        }
    }

    private float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    private IEnumerator HitFlashRoutine()
    {
        _propBlock.SetColor("_BaseColor", _hitFlashColor);
        _propBlock.SetColor("_Color", _hitFlashColor);
        for (int i = 0; i < _renderers.Length; i++)
            if (_renderers[i] != null) _renderers[i].SetPropertyBlock(_propBlock);

        yield return new WaitForSeconds(0.1f);

        if (_isSandyGlowing)
        {
            SetBossSandyGlow(true);
        }
        else
        {
            _propBlock.Clear();
            for (int i = 0; i < _renderers.Length; i++)
                if (_renderers[i] != null) _renderers[i].SetPropertyBlock(_propBlock);
        }
    }

    private GameObject CreateCircleTelegraph(Vector3 center, float radius)
    {
        GameObject go = new GameObject("BossCircleTelegraph");
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.loop = true;
        lr.positionCount = 40;
        lr.startWidth = 0.18f;
        lr.endWidth = 0.18f;
        lr.material = _telegraphRingMaterial != null ? _telegraphRingMaterial : new Material(Shader.Find("Sprites/Default"));
        lr.startColor = _telegraphColor;
        lr.endColor = _telegraphColor;

        for (int i = 0; i < 40; i++)
        {
            float angle = i * Mathf.PI * 2f / 40f;
            lr.SetPosition(i, center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
        }
        return go;
    }

    private GameObject CreateLineTelegraph(Vector3 start, Vector3 end, float width)
    {
        GameObject go = new GameObject("BossChargeTelegraph");
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.positionCount = 2;
        lr.startWidth = width;
        lr.endWidth = width;
        lr.material = _telegraphRingMaterial != null ? _telegraphRingMaterial : new Material(Shader.Find("Sprites/Default"));
        Color c = _telegraphColor;
        c.a = 0.35f;
        lr.startColor = c;
        lr.endColor = c;
        lr.SetPosition(0, start);
        lr.SetPosition(1, end);
        return go;
    }

    private void SpawnExpandingShockwave(Vector3 center, float maxRadius)
    {
        GameObject ring = CreateCircleTelegraph(center, maxRadius);
        Destroy(ring, 0.35f);
    }
}