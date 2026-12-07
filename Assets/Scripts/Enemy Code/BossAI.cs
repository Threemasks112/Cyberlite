using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

[RequireComponent(typeof(NavMeshAgent))]
public class BossAI : MonoBehaviour
{
    public static event System.Action BossDefeated;
    private static readonly HashSet<BossAI> _activeBosses = new HashSet<BossAI>();
    private static readonly HashSet<BossAI> _activeSandyBosses = new HashSet<BossAI>();
    public static int ActiveBossCount => _activeBosses.Count;

    public enum BossState { Idle, Chasing, Charging, Leaping, Sandevistan, Dead }

    [Header("References")]
    public NavMeshAgent agent;
    public Transform player;
    public Animator animator;
    [SerializeField] private LayerMask _groundLayer = ~0;

    [Header("Health & Phase 2")]
    public int maxHealth = 1200;
    public int currentHealth;
    [Range(0.1f, 0.9f)] public float phase2HealthPercent = 0.5f;
    private bool _isPhase2 = false;

    [Header("Movement Speeds")]
    public float walkSpeed = 4.2f;
    public float runSpeed = 7.2f;
    public float chargeSpeed = 18f;

    [Header("Distance Thresholds")]
    public float chargeMaxRange = 13f;
    public float jumpMinRange = 7.5f;

    [Header("Bull-Rush Charge (Sandevistan Launch)")]
    public int chargeDamage = 25;
    public float chargeTelegraphTime = 0.7f;
    public float chargeDuration = 0.7f;
    public float chargeHitRadius = 2.1f;
    public float chargeKnockbackDistance = 7.5f;
    public float chargeTimeScale = 0.35f;
    public float chargeCooldown = 4.2f;

    [Header("Jump Slam AoE")]
    public int slamDamage = 30;
    public float slamAoERadius = 5.0f;
    public float jumpDuration = 0.9f;
    public float jumpArcHeight = 5.5f;
    public float jumpAnimSpeed = 1f;
    public float jumpCooldown = 5.5f;

    [Header("Boss Sandevistan")]
    public float sandyStalkDuration = 2.0f;
    public float sandyDodgeWindow = 1.45f;
    public float sandyPlayerSlowMultiplier = 0.5f;
    public int sandyFinisherDamage = 35;
    public float sandyFinisherRadius = 5.2f;
    public float sandyCooldown = 9.5f;
    [SerializeField] private string _tintOverlayObjectName = "BossSandyTintOverlay";
    [SerializeField] private GameObject _bossSandyScreenTint;

    [Header("Visuals, Telegraphs & Void Material")]
    [ColorUsage(true, true)]
    [SerializeField] private Color _hitFlashColor = new Color(3f, 0.15f, 0.15f, 1f);
    [ColorUsage(true, true)]
    [SerializeField] private Color _sandyBodyGlowColor = new Color(2.4f, 0.25f, 3.2f, 1f);
    [ColorUsage(true, true)]
    [SerializeField] private Color _telegraphColor = new Color(4f, 0.25f, 0.05f, 1f);
    [SerializeField] private Material _telegraphRingMaterial;
    [SerializeField] private Material _blackwallMaterial;

    private BossState _state = BossState.Idle;
    private PlayerHealth _playerHealth;
    private PlayerController _playerController;
    private CharacterController _playerCC;

    private float _chargeTimer;
    private float _jumpTimer;
    private float _sandyTimer;

    private Renderer[] _renderers;
    private MaterialPropertyBlock _propBlock;
    private Coroutine _flashRoutine;
    private GameObject _activeTelegraph;
    private bool _chargeHitDealt;
    private bool _registeredWithGM;
    private bool _isBossTintActive;

    private void Awake()
    {
        currentHealth = maxHealth;

        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponentInChildren<Animator>();

        ResolvePlayerAndTint();

        _renderers = GetComponentsInChildren<Renderer>();
        _propBlock = new MaterialPropertyBlock();

        _chargeTimer = 1.2f;
        _jumpTimer = 2.5f;
        _sandyTimer = 4.5f;

        // EnemySpawner already calls GameMaster.RegisterEnemy() when spawning the boss
        _registeredWithGM = true;
    }

    private void OnEnable()
    {
        if (_state != BossState.Dead)
        {
            _activeBosses.Add(this);
        }
    }

    private void Start()
    {
        ResolvePlayerAndTint();
        SetBossTintActive(false);

        if (GameModeState.IsEndlessMode)
        {
            float hpMult = StatsManager.Instance != null
                ? StatsManager.Instance.GetEnemyHealthMultiplier()
                : 1f + (Mathf.Max(1, GameModeState.LoopCount) - 1) * 0.40f;
            maxHealth = Mathf.RoundToInt(maxHealth * hpMult);
            currentHealth = maxHealth;
        }
    }

    private void OnDisable()
    {
        _activeBosses.Remove(this);
        CleanupBossEffects();
    }

    private void OnDestroy()
    {
        _activeBosses.Remove(this);
        ClearActiveTelegraph();
        CleanupBossEffects();
    }

    private void Update()
    {
        if (_state == BossState.Dead) return;

        // Keep BossSandyTintOverlay hidden while paused so it never tints the pause menu
        if (Time.timeScale <= 0.001f || PauseMenu.IsPaused)
        {
            if (_bossSandyScreenTint != null && _bossSandyScreenTint.activeSelf)
                _bossSandyScreenTint.SetActive(false);
            return;
        }

        bool anyBossTintActive = _isBossTintActive || _activeSandyBosses.Count > 0;
        if (anyBossTintActive && _bossSandyScreenTint != null && !_bossSandyScreenTint.activeSelf)
        {
            _bossSandyScreenTint.SetActive(true);
        }

        if (player == null)
        {
            ResolvePlayerAndTint();
            if (player == null) return;
        }

        if (_playerHealth != null && _playerHealth.IsDead)
        {
            StopAllActions();
            return;
        }

        float cdRate = _isPhase2 ? 1.4f : 1f;
        if (_chargeTimer > 0f) _chargeTimer -= Time.deltaTime * cdRate;
        if (_jumpTimer > 0f) _jumpTimer -= Time.deltaTime * cdRate;
        if (_sandyTimer > 0f) _sandyTimer -= Time.deltaTime * cdRate;

        if (_state != BossState.Chasing && _state != BossState.Idle) return;

        float dist = FlatDistance(transform.position, player.position);

        // Priority 1: Boss Sandevistan
        if (_sandyTimer <= 0f && dist <= 13.5f)
        {
            StartCoroutine(SandevistanRoutine());
            return;
        }

        // Priority 2: Seismic Leap Slam AoE
        if (_jumpTimer <= 0f && (dist >= jumpMinRange || (dist < 4.0f && _chargeTimer > 0f)))
        {
            StartCoroutine(JumpSlamRoutine());
            return;
        }

        // Priority 3: Bull-Rush Charge
        if (_chargeTimer <= 0f && dist <= chargeMaxRange)
        {
            StartCoroutine(BullRushChargeRoutine());
            return;
        }

        ChasePlayer(dist);
    }

    private void ResolvePlayerAndTint()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        if (player != null)
        {
            if (_playerHealth == null) _playerHealth = player.GetComponent<PlayerHealth>();
            if (_playerController == null) _playerController = player.GetComponent<PlayerController>();
            if (_playerCC == null) _playerCC = player.GetComponent<CharacterController>();
        }

        if (_bossSandyScreenTint == null)
        {
            foreach (Image img in FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!string.IsNullOrEmpty(_tintOverlayObjectName) &&
                    string.Equals(img.gameObject.name, _tintOverlayObjectName, System.StringComparison.OrdinalIgnoreCase))
                {
                    _bossSandyScreenTint = img.gameObject;
                    break;
                }
            }

            if (_bossSandyScreenTint == null)
            {
                foreach (Image img in FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    string n = img.gameObject.name;
                    if (n.IndexOf("Boss", System.StringComparison.OrdinalIgnoreCase) >= 0 &&
                        n.IndexOf("Tint", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        _bossSandyScreenTint = img.gameObject;
                        break;
                    }
                }
            }
        }

        if (_bossSandyScreenTint != null)
        {
            Image tintImg = _bossSandyScreenTint.GetComponent<Image>();
            if (tintImg != null)
            {
                tintImg.raycastTarget = false;
                if (tintImg.color.a <= 0.01f)
                {
                    Color c = tintImg.color;
                    c.a = 0.38f;
                    tintImg.color = c;
                }
            }
        }
        else
        {
            Debug.LogWarning($"BossAI: Could not find '{_tintOverlayObjectName}' in the scene.");
        }
    }

    private void ChasePlayer(float dist)
    {
        _state = BossState.Chasing;
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = false;
            float targetSpeed = dist > 5.5f ? runSpeed : walkSpeed;
            if (_isPhase2) targetSpeed *= 1.25f;
            agent.speed = targetSpeed;
            agent.SetDestination(player.position);
            SetMoveAnim(targetSpeed);
        }
    }

    // =========================================================
    // 1. BULL-RUSH CHARGE (DASH STYLE + PURPLE TINT ON LAUNCH)
    // =========================================================
    private IEnumerator BullRushChargeRoutine()
    {
        _state = BossState.Charging;
        _chargeTimer = chargeCooldown;
        _chargeHitDealt = false;
        HaltAgent();

        if (animator != null) animator.SetTrigger("Roar");

        Vector3 chargeDir = player.position - transform.position;
        chargeDir.y = 0f;
        if (chargeDir.sqrMagnitude < 0.001f) chargeDir = transform.forward;
        chargeDir.Normalize();
        transform.rotation = Quaternion.LookRotation(chargeDir);

        ClearActiveTelegraph();
        _activeTelegraph = CreateLineTelegraph(
            transform.position,
            transform.position + chargeDir * (chargeSpeed * chargeDuration),
            chargeHitRadius * 1.6f
        );

        yield return new WaitForSeconds(chargeTelegraphTime);
        ClearActiveTelegraph();
        if (_state == BossState.Dead) yield break;

        _activeSandyBosses.Add(this);
        SetBossTintActive(true);
        SetBossSandyGlow(true);
        Time.timeScale = chargeTimeScale;
        Time.fixedDeltaTime = Mathf.Max(0.0001f, 0.02f * Time.timeScale);

        if (animator != null) animator.SetBool("isCharging", true);

        DashGhost ghost = GetComponent<DashGhost>();
        if (ghost != null) ghost.SpawnGhosts(gameObject, chargeDuration);

        float effectiveChargeSpeed = chargeSpeed * (_isPhase2 ? 1.2f : 1f);
        float elapsed = 0f;

        while (elapsed < chargeDuration && _state != BossState.Dead)
        {
            if (Time.timeScale > 0.001f)
            {
                float dt = Time.unscaledDeltaTime;
                elapsed += dt;
                float step = effectiveChargeSpeed * dt;

                if (agent != null && agent.enabled && agent.isOnNavMesh)
                {
                    agent.isStopped = false;
                    agent.Move(chargeDir * step);
                }
                else
                {
                    transform.position += chargeDir * step;
                }

                if (!_chargeHitDealt && FlatDistance(transform.position, player.position) <= chargeHitRadius)
                {
                    _chargeHitDealt = true;
                    DealDamageToPlayer(GetScaledDamage(chargeDamage));
                    ApplyKnockbackToPlayer(chargeDir, chargeKnockbackDistance);
                }
            }
            yield return null;
        }

        if (animator != null) animator.SetBool("isCharging", false);
        _activeSandyBosses.Remove(this);
        SetBossSandyGlow(false);
        SetBossTintActive(false);

        if (_activeSandyBosses.Count == 0 &&
            (_playerController == null || (!_playerController.IsPaused && !_playerController.IsRestoringTime)))
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }

        HaltAgent();
        yield return new WaitForSeconds(0.25f);
        if (_state != BossState.Dead) _state = BossState.Chasing;
    }

    // =========================================================
    // 2. SEISMIC LEAP SLAM (AoE RING)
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

        FaceTarget(targetPos, 30f);

        float prevAnimSpeed = animator != null ? animator.speed : 1f;
        if (animator != null)
        {
            animator.speed = jumpAnimSpeed;
            animator.SetTrigger("JumpAttack");
        }

        ClearActiveTelegraph();
        _activeTelegraph = CreateCircleTelegraph(targetPos, slamAoERadius);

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

        if (animator != null) animator.speed = prevAnimSpeed;

        ClearActiveTelegraph();
        if (_state == BossState.Dead) yield break;

        transform.position = targetPos;
        ReenableAgent();

        SpawnExpandingShockwave(targetPos, slamAoERadius);
        if (FlatDistance(transform.position, player.position) <= slamAoERadius)
        {
            DealDamageToPlayer(GetScaledDamage(slamDamage));
            ApplyKnockbackToPlayer((player.position - transform.position).normalized, 6f);
        }

        yield return new WaitForSeconds(0.35f);
        if (_state != BossState.Dead) _state = BossState.Chasing;
    }

    // =========================================================
    // 3. SIGNATURE: BOSS SANDEVISTAN -> DODGE WINDOW -> AoE
    // =========================================================
    private IEnumerator SandevistanRoutine()
    {
        _state = BossState.Sandevistan;
        _sandyTimer = sandyCooldown;
        HaltAgent();

        if (animator != null) animator.SetTrigger("Flex");
        _activeSandyBosses.Add(this);
        SetBossTintActive(true);
        SetBossSandyGlow(true);
        if (_playerController != null) _playerController.SetBossSandevistanDebuff(true, sandyPlayerSlowMultiplier);

        yield return new WaitForSeconds(0.4f);

        ReenableAgent();
        float stalkElapsed = 0f;
        while (stalkElapsed < sandyStalkDuration && _state != BossState.Dead)
        {
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = false;
                agent.speed = walkSpeed * 1.5f;
                agent.SetDestination(player.position);
                SetMoveAnim(walkSpeed);
            }

            DashGhost ghost = GetComponent<DashGhost>();
            if (ghost != null && Mathf.FloorToInt(stalkElapsed * 10f) % 2 == 0)
            {
                ghost.SpawnGhosts(gameObject, 0.1f);
            }

            if (FlatDistance(transform.position, player.position) <= 2.6f)
                break;

            stalkElapsed += Time.deltaTime;
            yield return null;
        }

        HaltAgent();
        _activeSandyBosses.Remove(this);
        SetBossSandyGlow(false);
        SetBossTintActive(false);
        if (_activeSandyBosses.Count == 0 && _playerController != null)
        {
            _playerController.SetBossSandevistanDebuff(false);
        }

        FaceTarget(player.position, 30f);
        if (animator != null) animator.SetTrigger("Swipe");

        ClearActiveTelegraph();
        _activeTelegraph = CreateCircleTelegraph(transform.position, sandyFinisherRadius);

        yield return new WaitForSeconds(sandyDodgeWindow);

        ClearActiveTelegraph();
        if (_state == BossState.Dead) yield break;

        SpawnExpandingShockwave(transform.position, sandyFinisherRadius);
        if (FlatDistance(transform.position, player.position) <= sandyFinisherRadius)
        {
            DealDamageToPlayer(GetScaledDamage(sandyFinisherDamage));
            ApplyKnockbackToPlayer((player.position - transform.position).normalized, 9f);
        }

        yield return new WaitForSeconds(0.35f);
        if (_state != BossState.Dead) _state = BossState.Chasing;
    }

    // =========================================================
    // DAMAGE, PHASE 2 & CLEANUP HELPERS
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
            _chargeTimer = Mathf.Min(_chargeTimer, 0.8f);
            _jumpTimer = Mathf.Min(_jumpTimer, 1.5f);

            if (animator != null) animator.SetTrigger("Roar");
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
        if (_state == BossState.Dead) return;
        _state = BossState.Dead;
        _activeBosses.Remove(this);
        StopAllCoroutines();

        ClearActiveTelegraph();
        CleanupBossEffects();

        HaltAgent();
        if (agent != null) agent.enabled = false;

        foreach (Collider col in GetComponentsInChildren<Collider>())
        {
            col.enabled = false;
        }

        if (animator != null)
        {
            animator.speed = 1f;
            animator.SetBool("isCharging", false);
            SetMoveAnim(0f);
            animator.SetTrigger("Die");
        }

        if (GameMaster.Instance != null && _registeredWithGM)
        {
            GameMaster.Instance.RegisterDeadEnemy();
            _registeredWithGM = false;
        }

        // Only fire BossDefeated once EVERY boss in the room is dead
        if (_activeBosses.Count == 0)
        {
            BossDefeated?.Invoke();
        }

        Destroy(gameObject, 4.0f);
    }

    private void SetBossTintActive(bool active)
    {
        _isBossTintActive = active;

        if (_bossSandyScreenTint == null)
        {
            ResolvePlayerAndTint();
        }

        if (_bossSandyScreenTint != null)
        {
            bool anyActive = active || _activeSandyBosses.Count > 0;
            bool shouldShow = anyActive && Time.timeScale > 0.001f && !PauseMenu.IsPaused;

            if (shouldShow)
            {
                Canvas parentCanvas = _bossSandyScreenTint.GetComponentInParent<Canvas>(true);
                if (parentCanvas != null && !parentCanvas.gameObject.activeSelf)
                {
                    parentCanvas.gameObject.SetActive(true);
                }

                Image tintImg = _bossSandyScreenTint.GetComponent<Image>();
                if (tintImg != null)
                {
                    tintImg.enabled = true;
                    if (tintImg.color.a <= 0.01f)
                    {
                        Color c = tintImg.color;
                        c.a = 0.38f;
                        tintImg.color = c;
                    }
                }
            }

            _bossSandyScreenTint.SetActive(shouldShow);
        }
    }

    private void SetBossSandyGlow(bool active)
    {
        if (_renderers == null || _renderers.Length == 0) return;
        if (_propBlock == null) _propBlock = new MaterialPropertyBlock();

        if (active)
        {
            _propBlock.SetColor("_BaseColor", _sandyBodyGlowColor);
            _propBlock.SetColor("_Color", _sandyBodyGlowColor);
            _propBlock.SetColor("_EmissionColor", _sandyBodyGlowColor);
        }
        else
        {
            _propBlock.Clear();
        }

        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i] != null) _renderers[i].SetPropertyBlock(_propBlock);
        }
    }

    private void CleanupBossEffects()
    {
        _activeSandyBosses.Remove(this);
        SetBossTintActive(false);
        SetBossSandyGlow(false);

        if (_activeSandyBosses.Count == 0)
        {
            if (_playerController != null)
            {
                _playerController.SetBossSandevistanDebuff(false);
            }

            if (_playerController == null || (!_playerController.IsPaused && !_playerController.IsRestoringTime))
            {
                Time.timeScale = 1f;
                Time.fixedDeltaTime = 0.02f;
            }
        }
    }

    private void ClearActiveTelegraph()
    {
        if (_activeTelegraph != null)
        {
            Destroy(_activeTelegraph);
            _activeTelegraph = null;
        }
    }

    private int GetScaledDamage(int baseDamage)
    {
        if (!GameModeState.IsEndlessMode) return baseDamage;
        float mult = StatsManager.Instance != null
            ? StatsManager.Instance.GetEnemyDamageMultiplier()
            : 1f + (Mathf.Max(1, GameModeState.LoopCount) - 1) * 0.20f;
        return Mathf.RoundToInt(baseDamage * mult);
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
        ClearActiveTelegraph();
        CleanupBossEffects();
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
        if (_renderers != null)
        {
            if (_propBlock == null) _propBlock = new MaterialPropertyBlock();
            _propBlock.SetColor("_BaseColor", _hitFlashColor);
            _propBlock.SetColor("_Color", _hitFlashColor);
            for (int i = 0; i < _renderers.Length; i++)
                if (_renderers[i] != null) _renderers[i].SetPropertyBlock(_propBlock);
        }

        yield return new WaitForSeconds(0.1f);

        if (_renderers != null && _propBlock != null)
        {
            _propBlock.Clear();
            for (int i = 0; i < _renderers.Length; i++)
                if (_renderers[i] != null) _renderers[i].SetPropertyBlock(_propBlock);
        }
    }

    private GameObject CreateLineTelegraph(Vector3 start, Vector3 end, float width)
    {
        GameObject go = new GameObject("BossChargeTelegraph");
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        float groundY = GetGroundHeight(start);
        start.y = groundY + 0.04f;
        end.y = groundY + 0.04f;

        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.alignment = LineAlignment.TransformZ;
        lr.positionCount = 2;
        lr.startWidth = width;
        lr.endWidth = width;
        lr.numCapVertices = 4;
        lr.material = _telegraphRingMaterial != null ? _telegraphRingMaterial : new Material(Shader.Find("Sprites/Default"));

        Color c = _telegraphColor;
        c.a = 0.45f;
        lr.startColor = c;
        lr.endColor = c;

        lr.SetPosition(0, start);
        lr.SetPosition(1, end);
        return go;
    }

    private GameObject CreateCircleTelegraph(Vector3 center, float radius)
    {
        GameObject go = new GameObject("BossCircleTelegraph");
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        float groundY = GetGroundHeight(center);
        center.y = groundY + 0.04f;

        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.alignment = LineAlignment.TransformZ;
        lr.loop = true;
        lr.positionCount = 48;
        lr.startWidth = 0.22f;
        lr.endWidth = 0.22f;
        lr.material = _telegraphRingMaterial != null ? _telegraphRingMaterial : new Material(Shader.Find("Sprites/Default"));
        lr.startColor = _telegraphColor;
        lr.endColor = _telegraphColor;

        for (int i = 0; i < 48; i++)
        {
            float angle = i * Mathf.PI * 2f / 48f;
            lr.SetPosition(i, center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
        }
        return go;
    }

    private float GetGroundHeight(Vector3 origin)
    {
        if (Physics.Raycast(origin + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 15f, _groundLayer, QueryTriggerInteraction.Ignore))
            return hit.point.y;

        if (NavMesh.SamplePosition(origin, out NavMeshHit navHit, 4f, NavMesh.AllAreas))
            return navHit.position.y;

        return origin.y;
    }

    private void SpawnExpandingShockwave(Vector3 center, float maxRadius)
    {
        GameObject ring = CreateCircleTelegraph(center, maxRadius);
        Destroy(ring, 0.35f);
    }
}