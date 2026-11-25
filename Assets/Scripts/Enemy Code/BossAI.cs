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

    [Header("Health & Phase 2")]
    public int maxHealth = 1200;
    public int currentHealth;
    [Range(0.1f, 0.9f)] public float phase2HealthPercent = 0.5f;
    private bool _isPhase2;

    [Header("Movement & Ranges")]
    public float walkSpeed = 3.8f;
    public float chargeSpeed = 16.0f;
    public float closeRange = 3.8f;
    public float chargeMinRange = 4.2f;
    public float chargeMaxRange = 10.5f;
    public float jumpMinRange = 6.0f;

    [Header("Special Ability Global Recovery")]
    [Tooltip("Minimum seconds after any special attack where the Boss walks and uses close melee.")]
    public float specialRecoveryCooldown = 2.5f;

    [Header("Close Melee")]
    public int meleeDamage = 20;
    public float meleeRadius = 3.6f;
    public float meleeKnockback = 10f;
    public float meleeCooldown = 1.6f;

    [Header("Bull-Rush Charge")]
    public int chargeDamage = 25;
    public float chargeTelegraphTime = 0.85f;
    public float chargeDuration = 0.75f;
    public float chargeHitRadius = 2.0f;
    public float chargeKnockback = 7.5f;
    public float chargeCooldown = 6.5f;
    [Range(0.1f, 1f)] public float chargeTimeScale = 0.35f;
    public float chargeTimeRecoveryDuration = 0.25f;

    [Header("Leap Slam")]
    public int slamDamage = 30;
    public float slamRadius = 5.0f;
    public float jumpDuration = 0.95f;
    [Tooltip("Exact length in seconds of your trimmed JumpAttack animation clip.")]
    public float jumpClipLength = 2.0f;
    public float jumpArcHeight = 5.5f;
    public float jumpCooldown = 5.5f;
    public float postLandTurnDuration = 0.35f;

    [Header("Boss Sandevistan")]
    public float sandyStalkDuration = 2.2f;
    public float sandyDodgeWindow = 1.6f;
    public float sandySlowMultiplier = 0.5f;
    public int sandyFinisherDamage = 35;
    public float sandyFinisherRadius = 5.2f;
    public float sandyCooldown = 14.0f;
    [Tooltip("Optional: leave blank to auto-find BossSandyTintOverlay under SandevistanCanvas at runtime.")]
    [SerializeField] private GameObject _bossSandyScreenTint;
    [SerializeField] private string _sandyTintOverlayName = "BossSandyTintOverlay";
    [SerializeField] private float _sandyTintMaxAlpha = 0.35f;
    [SerializeField] private float _sandyTintFadeOut = 0.35f;
    [ColorUsage(true, true)]
    [SerializeField] private Color _sandyBodyGlowColor = new Color(2.5f, 0.08f, 0.25f, 1f);

    [Header("Visuals, Telegraphs & Void Material")]
    [Tooltip("Set this to your Ground/Floor layer so telegraphs ignore Boss and Player colliders.")]
    [SerializeField] private LayerMask _groundLayer = ~0;
    [ColorUsage(true, true)]
    [SerializeField] private Color _hitFlashColor = new Color(3f, 0.15f, 0.15f, 1f);
    [ColorUsage(true, true)]
    [SerializeField] private Color _telegraphColor = new Color(4f, 0.25f, 0.05f, 1f);
    [SerializeField] private Material _telegraphRingMaterial;
    [SerializeField] private Material _blackwallMaterial;

    private BossState _state = BossState.Idle;
    private PlayerHealth _playerHealth;
    private PlayerController _playerController;
    private Rigidbody _playerRb;
    private CharacterController _playerCC;
    private DashGhost _dashGhost;

    private float _spawnHeightOffset;
    private float _meleeTimer;
    private float _chargeTimer = 3.0f;
    private float _jumpTimer = 1.5f;
    private float _sandyTimer = 7.0f;
    private float _globalSpecialTimer = 0f;

    private Renderer[] _renderers;
    private MaterialPropertyBlock _propBlock;
    private Coroutine _flashRoutine;
    private Coroutine _sandyTintFadeRoutine;
    private Coroutine _timeRecoveryRoutine;
    private bool _isSandyGlowing;
    private bool _isSandyTintActive;

    private void Awake()
    {
        StatsManager stats = StatsManager.Instance;
        if (stats != null && GameModeState.IsEndlessMode)
        {
            maxHealth = Mathf.Max(1, Mathf.RoundToInt(maxHealth * stats.GetEnemyHealthMultiplier()));

            float dmgMult = stats.GetEnemyDamageMultiplier();
            meleeDamage = Mathf.Max(1, Mathf.RoundToInt(meleeDamage * dmgMult));
            chargeDamage = Mathf.Max(1, Mathf.RoundToInt(chargeDamage * dmgMult));
            slamDamage = Mathf.Max(1, Mathf.RoundToInt(slamDamage * dmgMult));
            sandyFinisherDamage = Mathf.Max(1, Mathf.RoundToInt(sandyFinisherDamage * dmgMult));

            float spdMult = stats.GetEnemySpeedMultiplier();
            walkSpeed *= spdMult;
            chargeSpeed *= spdMult;
        }

        currentHealth = maxHealth;

        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        _dashGhost = GetComponent<DashGhost>();

        if (agent != null)
        {
            agent.updatePosition = false;
            agent.updateRotation = false;
            if (agent.stoppingDistance < 2.2f)
                agent.stoppingDistance = 2.6f;

            _spawnHeightOffset = transform.position.y - agent.nextPosition.y;
        }

        ResolvePlayerAndTint();

        _renderers = GetComponentsInChildren<Renderer>();
        _propBlock = new MaterialPropertyBlock();
    }

    private void ResolvePlayerAndTint()
    {
        if (player == null)
        {
            GameObject p = GameObject.Find("Player");
            if (p == null) p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        if (player != null)
        {
            if (_playerHealth == null) _playerHealth = player.GetComponent<PlayerHealth>();
            if (_playerController == null) _playerController = player.GetComponent<PlayerController>();
            if (_playerRb == null) _playerRb = player.GetComponent<Rigidbody>();
            if (_playerCC == null) _playerCC = player.GetComponent<CharacterController>();
        }

        if (_bossSandyScreenTint == null && !string.IsNullOrEmpty(_sandyTintOverlayName))
        {
            GameObject canvasObj = GameObject.Find("SandevistanCanvas");
            if (canvasObj != null)
            {
                Transform child = canvasObj.transform.Find(_sandyTintOverlayName);
                if (child != null) _bossSandyScreenTint = child.gameObject;
            }

            if (_bossSandyScreenTint == null)
            {
                _bossSandyScreenTint = GameObject.Find(_sandyTintOverlayName);
            }
        }

        if (_bossSandyScreenTint != null)
        {
            Image img = _bossSandyScreenTint.GetComponent<Image>();
            if (img != null) img.raycastTarget = false;
        }
    }

    private void Update()
    {
        if (_state == BossState.Dead) return;

        // Keep boss tint hidden while paused so it never sits over the pause menu
        if (Time.timeScale <= 0.001f)
        {
            if (_bossSandyScreenTint != null && _bossSandyScreenTint.activeSelf)
            {
                _bossSandyScreenTint.SetActive(false);
            }
            return;
        }

        if (_isSandyTintActive && _bossSandyScreenTint != null && !_bossSandyScreenTint.activeSelf)
        {
            _bossSandyScreenTint.SetActive(true);
        }

        if (player == null)
        {
            ResolvePlayerAndTint();
            if (player == null) return;
        }

        if (_state == BossState.Chasing && agent != null && agent.enabled)
        {
            Vector3 nextPos = agent.nextPosition;
            nextPos.y += _spawnHeightOffset;
            transform.position = nextPos;
        }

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
        if (_globalSpecialTimer > 0f) _globalSpecialTimer -= Time.deltaTime;

        if (_state != BossState.Chasing && _state != BossState.Idle) return;

        float dist = FlatDistance(transform.position, player.position);

        if (_globalSpecialTimer <= 0f)
        {
            if (_sandyTimer <= 0f && dist <= 13f)
            {
                StartCoroutine(SandevistanRoutine());
                return;
            }

            if (_jumpTimer <= 0f && dist >= jumpMinRange)
            {
                StartCoroutine(JumpSlamRoutine());
                return;
            }

            if (_chargeTimer <= 0f && dist >= chargeMinRange && dist <= chargeMaxRange)
            {
                StartCoroutine(BullRushChargeRoutine());
                return;
            }
        }

        if (dist <= closeRange)
        {
            if (_meleeTimer <= 0f)
                StartCoroutine(CloseMeleeRoutine());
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
        if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;

        agent.isStopped = false;
        float speed = _isPhase2 ? walkSpeed * 1.25f : walkSpeed;
        agent.speed = speed;
        agent.SetDestination(player.position);

        Vector3 steerTarget = agent.hasPath ? agent.steeringTarget : player.position;
        FaceTarget(steerTarget, 8f);
        SetMoveAnim(Mathf.Max(agent.velocity.magnitude, speed));
    }

    // ---------------------------------------------------------
    // 1. CLOSE MELEE (PUNCH / SWIPE)
    // ---------------------------------------------------------
    private IEnumerator CloseMeleeRoutine()
    {
        _state = BossState.Attacking;
        _meleeTimer = meleeCooldown;
        HaltAgent();

        bool heavySwipe = Random.value > 0.45f;

        float t = 0f;
        while (t < 0.14f && _state != BossState.Dead)
        {
            FaceTarget(player.position, 14f);
            t += Time.deltaTime;
            yield return null;
        }

        TriggerAnim(heavySwipe ? "Swipe" : "Punch");
        yield return new WaitForSeconds(0.45f);

        if (_state != BossState.Dead && FlatDistance(transform.position, player.position) <= meleeRadius)
        {
            DealDamage(meleeDamage);
            if (heavySwipe)
                ApplyKnockback((player.position - transform.position).normalized, meleeKnockback);
        }

        yield return new WaitForSeconds(0.45f);
        FinishAbility(false);
    }

    // ---------------------------------------------------------
    // 2. MID-RANGE DASH CHARGE (SANDEVISTAN TINT & SLOW ON LAUNCH)
    // ---------------------------------------------------------
    private IEnumerator BullRushChargeRoutine()
    {
        _state = BossState.Charging;
        _chargeTimer = chargeCooldown;
        HaltAgent();

        TriggerAnim("Roar");

        Vector3 dir = player.position - transform.position;
        dir.y = 0f;
        dir = dir.sqrMagnitude > 0.001f ? dir.normalized : transform.forward;

        float activeChargeSpeed = chargeSpeed * (_isPhase2 ? 1.2f : 1f);
        float chargeDistance = activeChargeSpeed * chargeDuration;
        GameObject laneTelegraph = CreateLineTelegraph(
            transform.position,
            transform.position + dir * chargeDistance,
            chargeHitRadius * 1.6f
        );

        float tele = 0f;
        while (tele < chargeTelegraphTime && _state != BossState.Dead)
        {
            FaceTarget(transform.position + dir, 14f);
            tele += Time.deltaTime;
            yield return null;
        }

        if (laneTelegraph != null) Destroy(laneTelegraph);
        if (_state == BossState.Dead) yield break;

        if (_timeRecoveryRoutine != null) StopCoroutine(_timeRecoveryRoutine);
        Time.timeScale = chargeTimeScale;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;

        SetBossSandyGlow(true);
        EnableBossSandyTint();

        transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        ResetTriggers();
        SetMoveAnim(0f);
        if (animator != null) animator.SetBool("isCharging", true);

        if (_dashGhost != null)
            _dashGhost.SpawnGhosts(gameObject, chargeDuration);

        bool hitDealt = false;
        float elapsed = 0f;
        while (elapsed < chargeDuration && _state != BossState.Dead)
        {
            float step = activeChargeSpeed * Time.unscaledDeltaTime;

            if (Physics.Raycast(transform.position + Vector3.up * 1f, dir, step + 1.2f, _groundLayer, QueryTriggerInteraction.Ignore))
                break;

            Vector3 delta = dir * step;

            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.Move(delta);
                Vector3 nextPos = agent.nextPosition;
                nextPos.y += _spawnHeightOffset;
                transform.position = nextPos;
            }
            else
            {
                transform.position += delta;
            }

            if (!hitDealt && FlatDistance(transform.position, player.position) <= chargeHitRadius)
            {
                hitDealt = true;
                DealDamage(chargeDamage);
                ApplyKnockback(dir, chargeKnockback);
            }

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        if (animator != null) animator.SetBool("isCharging", false);
        SetBossSandyGlow(false);
        DisableBossSandyTint();

        if (_timeRecoveryRoutine != null) StopCoroutine(_timeRecoveryRoutine);
        _timeRecoveryRoutine = StartCoroutine(SmoothRestoreTime(chargeTimeRecoveryDuration));

        HaltAgent();

        yield return new WaitForSecondsRealtime(0.25f);
        FinishAbility(true);
    }

    private IEnumerator SmoothRestoreTime(float duration)
    {
        float startScale = Time.timeScale;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (Time.timeScale > 0.001f)
            {
                Time.timeScale = Mathf.Lerp(startScale, 1f, elapsed / duration);
                Time.fixedDeltaTime = 0.02f * Time.timeScale;
                elapsed += Time.unscaledDeltaTime;
            }
            yield return null;
        }

        if (_playerController == null || !_playerController.IsPaused)
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }
    }

    // ---------------------------------------------------------
    // 3. LONG-RANGE LEAP SLAM (STAYS IN PLACE & TURNS AFTER LANDING)
    // ---------------------------------------------------------
    private IEnumerator JumpSlamRoutine()
    {
        _state = BossState.Leaping;
        _jumpTimer = jumpCooldown;
        HaltAgent();

        Vector3 startPos = transform.position;
        Vector3 targetPos = player.position;
        float floorY = GetGroundHeight(targetPos);

        if (NavMesh.SamplePosition(targetPos, out NavMeshHit hit, 5f, NavMesh.AllAreas))
        {
            floorY = hit.position.y;
            targetPos = hit.position + Vector3.up * _spawnHeightOffset;
        }
        else
        {
            targetPos.y = startPos.y;
        }

        SnapFaceTarget(targetPos);

        if (animator != null && jumpDuration > 0.05f)
            animator.SetFloat("JumpAnimSpeed", jumpClipLength / jumpDuration);

        TriggerAnim("JumpAttack");
        GameObject ringObj = CreateCircleTelegraphAtHeight(targetPos, floorY, slamRadius);

        if (agent != null) agent.enabled = false;

        float elapsed = 0f;
        while (elapsed < jumpDuration && _state != BossState.Dead)
        {
            float t = elapsed / jumpDuration;
            Vector3 pos = Vector3.Lerp(startPos, targetPos, t);
            pos.y += Mathf.Sin(t * Mathf.PI) * jumpArcHeight;
            transform.position = pos;

            FaceTarget(targetPos, 14f);
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (ringObj != null) Destroy(ringObj);
        if (_state == BossState.Dead) yield break;

        transform.position = targetPos;
        ReenableAgent();
        HaltAgent();
        ResetTriggers();
        if (animator != null)
            animator.SetFloat("JumpAnimSpeed", 1f);

        SpawnExpandingShockwave(targetPos, floorY, slamRadius);
        if (FlatDistance(transform.position, player.position) <= slamRadius)
        {
            DealDamage(slamDamage);
            ApplyKnockback((player.position - transform.position).normalized, 6f);
        }

        float turnElapsed = 0f;
        while (turnElapsed < postLandTurnDuration && _state != BossState.Dead)
        {
            transform.position = targetPos;
            FaceTarget(player.position, 10f);
            turnElapsed += Time.deltaTime;
            yield return null;
        }

        FinishAbility(true);
    }

    // ---------------------------------------------------------
    // 4. BOSS SANDEVISTAN (PURPLE TINT + BODY GLOW + PULSE)
    // ---------------------------------------------------------
    private IEnumerator SandevistanRoutine()
    {
        _state = BossState.Sandevistan;
        _sandyTimer = sandyCooldown;
        HaltAgent();
        ResetTriggers();

        float turnTime = 0f;
        while (turnTime < 0.18f && _state != BossState.Dead)
        {
            FaceTarget(player.position, 14f);
            turnTime += Time.deltaTime;
            yield return null;
        }

        TriggerAnim("Flex");
        SetBossSandyGlow(true);
        EnableBossSandyTint();
        StartCoroutine(AnimateSandyActivationWave());

        if (_playerController != null) _playerController.SetBossSandevistanDebuff(true, sandySlowMultiplier);
        if (_dashGhost != null) _dashGhost.SpawnGhosts(gameObject, sandyStalkDuration + 0.45f);

        float flex = 0f;
        while (flex < 0.45f && _state != BossState.Dead)
        {
            FaceTarget(player.position, 10f);
            flex += Time.deltaTime;
            yield return null;
        }

        ReenableAgent();
        ResetTriggers();

        float stalk = 0f;
        while (stalk < sandyStalkDuration && _state != BossState.Dead)
        {
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = false;
                agent.speed = walkSpeed * 1.45f;
                agent.SetDestination(player.position);

                Vector3 nextPos = agent.nextPosition;
                nextPos.y += _spawnHeightOffset;
                transform.position = nextPos;

                Vector3 steer = agent.hasPath ? agent.steeringTarget : player.position;
                FaceTarget(steer, 10f);
                SetMoveAnim(walkSpeed);
            }

            if (FlatDistance(transform.position, player.position) <= 2.8f)
                break;

            stalk += Time.deltaTime;
            yield return null;
        }

        HaltAgent();
        SetBossSandyGlow(false);
        DisableBossSandyTint();
        if (_playerController != null) _playerController.SetBossSandevistanDebuff(false);

        FaceTarget(player.position, 14f);
        TriggerAnim("Swipe");

        float floorY = GetGroundHeight(transform.position);
        GameObject dangerRing = CreateCircleTelegraphAtHeight(transform.position, floorY, sandyFinisherRadius);

        yield return new WaitForSeconds(sandyDodgeWindow);

        if (dangerRing != null) Destroy(dangerRing);
        if (_state == BossState.Dead) yield break;

        SpawnExpandingShockwave(transform.position, floorY, sandyFinisherRadius);
        if (FlatDistance(transform.position, player.position) <= sandyFinisherRadius)
        {
            DealDamage(sandyFinisherDamage);
            ApplyKnockback((player.position - transform.position).normalized, 9f);
        }

        yield return new WaitForSeconds(0.4f);
        FinishAbility(true);
    }

    // ---------------------------------------------------------
    // SANDEVISTAN VISUALS (PURPLE SCREEN TINT + GLOW + PULSE)
    // ---------------------------------------------------------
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
        if (_bossSandyScreenTint == null) ResolvePlayerAndTint();
        if (_bossSandyScreenTint == null) return;

        if (_sandyTintFadeRoutine != null) StopCoroutine(_sandyTintFadeRoutine);

        _isSandyTintActive = true;
        _bossSandyScreenTint.SetActive(Time.timeScale > 0.001f);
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
        _isSandyTintActive = false;
        if (_bossSandyScreenTint == null) return;

        if (_sandyTintFadeRoutine != null) StopCoroutine(_sandyTintFadeRoutine);

        if (!_bossSandyScreenTint.activeInHierarchy || Time.timeScale <= 0.001f)
        {
            Image img = _bossSandyScreenTint.GetComponent<Image>();
            if (img != null)
            {
                Color c = img.color;
                c.a = 0f;
                img.color = c;
            }
            _bossSandyScreenTint.SetActive(false);
            return;
        }

        _sandyTintFadeRoutine = StartCoroutine(FadeOutBossSandyTint());
    }

    private IEnumerator FadeOutBossSandyTint()
    {
        Image img = _bossSandyScreenTint != null ? _bossSandyScreenTint.GetComponent<Image>() : null;
        if (img != null)
        {
            Color startColor = img.color;
            float startAlpha = startColor.a;
            float elapsed = 0f;

            while (elapsed < _sandyTintFadeOut)
            {
                if (Time.timeScale > 0.001f)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float a = Mathf.Lerp(startAlpha, 0f, elapsed / _sandyTintFadeOut);
                    img.color = new Color(startColor.r, startColor.g, startColor.b, a);
                }
                yield return null;
            }

            img.color = new Color(startColor.r, startColor.g, startColor.b, 0f);
        }

        if (_bossSandyScreenTint != null) _bossSandyScreenTint.SetActive(false);
        _sandyTintFadeRoutine = null;
    }

    private IEnumerator AnimateSandyActivationWave()
    {
        GameObject waveObj = new GameObject("BossSandyPulseWave");
        waveObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        LineRenderer lr = waveObj.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.alignment = LineAlignment.TransformZ;
        lr.loop = true;
        lr.positionCount = 48;
        lr.startWidth = 0.25f;
        lr.endWidth = 0.25f;
        lr.material = _telegraphRingMaterial != null
            ? _telegraphRingMaterial
            : new Material(Shader.Find("Sprites/Default"));
        lr.startColor = _sandyBodyGlowColor;
        lr.endColor = _sandyBodyGlowColor;

        Vector3 center = transform.position;
        center.y = GetGroundHeight(center) + 0.05f;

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

    // ---------------------------------------------------------
    // FLAT GROUND TELEGRAPHS
    // ---------------------------------------------------------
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
        lr.material = _telegraphRingMaterial != null
            ? _telegraphRingMaterial
            : new Material(Shader.Find("Sprites/Default"));

        Color c = _telegraphColor;
        c.a = 0.45f;
        lr.startColor = c;
        lr.endColor = c;

        lr.SetPosition(0, start);
        lr.SetPosition(1, end);
        return go;
    }

    private GameObject CreateCircleTelegraphAtHeight(Vector3 center, float floorY, float radius)
    {
        GameObject go = new GameObject("BossCircleTelegraph");
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        center.y = floorY + 0.04f;

        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.alignment = LineAlignment.TransformZ;
        lr.loop = true;
        lr.positionCount = 48;
        lr.startWidth = 0.22f;
        lr.endWidth = 0.22f;
        lr.material = _telegraphRingMaterial != null
            ? _telegraphRingMaterial
            : new Material(Shader.Find("Sprites/Default"));
        lr.startColor = _telegraphColor;
        lr.endColor = _telegraphColor;

        for (int i = 0; i < 48; i++)
        {
            float angle = i * Mathf.PI * 2f / 48f;
            lr.SetPosition(i, center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
        }
        return go;
    }

    private void SpawnExpandingShockwave(Vector3 center, float floorY, float maxRadius)
    {
        GameObject ring = CreateCircleTelegraphAtHeight(center, floorY, maxRadius);
        Destroy(ring, 0.35f);
    }

    private float GetGroundHeight(Vector3 origin)
    {
        if (Physics.Raycast(origin + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 15f, _groundLayer, QueryTriggerInteraction.Ignore))
            return hit.point.y;

        if (NavMesh.SamplePosition(origin, out NavMeshHit navHit, 4f, NavMesh.AllAreas))
            return navHit.position.y;

        return origin.y;
    }

    // ---------------------------------------------------------
    // DAMAGE, PHASE 2 VOID MATERIAL & HELPERS
    // ---------------------------------------------------------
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
                TriggerAnim("Roar");

            if (_blackwallMaterial != null)
            {
                _blackwallMaterial.SetVector("_ScrollSpeed", new Vector4(0.35f, 0.9f, 0f, 0f));
                _blackwallMaterial.SetFloat("_SpikeIntensity", 0.32f);
            }
        }

        if (currentHealth <= 0)
            Die();
    }

    private void Die()
    {
        _state = BossState.Dead;
        StopAllCoroutines();
        _isSandyTintActive = false;

        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;

        SetBossSandyGlow(false);
        if (_bossSandyScreenTint != null) _bossSandyScreenTint.SetActive(false);
        if (_playerController != null) _playerController.SetBossSandevistanDebuff(false);

        HaltAgent();
        if (agent != null) agent.enabled = false;

        foreach (Collider col in GetComponentsInChildren<Collider>())
            col.enabled = false;

        if (animator != null)
        {
            ResetTriggers();
            animator.SetBool("isCharging", false);
            animator.SetFloat("JumpAnimSpeed", 1f);
            SetMoveAnim(0f);
            animator.SetTrigger("Die");
        }

        // Counts the kill and notifies the victory screen
        if (GameMaster.Instance != null) GameMaster.Instance.RegisterDeadEnemy();
        BossDefeated?.Invoke();

        Destroy(gameObject, 4.0f);
    }

    private void DealDamage(int dmg)
    {
        if (_playerHealth != null && !_playerHealth.IsDead)
            _playerHealth.TakeDamage(dmg);
    }

    private void ApplyKnockback(Vector3 direction, float distance)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude <= 0.001f) return;

        if (_playerCC != null && _playerCC.enabled)
            StartCoroutine(KnockbackCharRoutine(direction.normalized, distance, 0.22f));
        else if (_playerRb != null)
            StartCoroutine(KnockbackRoutine(direction.normalized, distance, 0.22f));
    }

    private IEnumerator KnockbackCharRoutine(Vector3 dir, float totalDist, float duration)
    {
        float elapsed = 0f;
        float speed = totalDist / duration;
        while (elapsed < duration && _playerCC != null && _playerCC.enabled)
        {
            _playerCC.Move(dir * (speed * Time.deltaTime));
            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    private IEnumerator KnockbackRoutine(Vector3 dir, float totalDist, float duration)
    {
        float elapsed = 0f;
        float speed = totalDist / duration;
        while (elapsed < duration && _playerRb != null)
        {
            _playerRb.MovePosition(_playerRb.position + dir * speed * Time.deltaTime);
            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    private void FinishAbility(bool wasSpecialAttack)
    {
        if (_state == BossState.Dead) return;
        ResetTriggers();
        if (animator != null)
        {
            animator.SetBool("isCharging", false);
            animator.SetFloat("JumpAnimSpeed", 1f);
        }

        if (wasSpecialAttack)
            _globalSpecialTimer = specialRecoveryCooldown;

        _state = BossState.Chasing;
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
            if (agent.isOnNavMesh)
            {
                agent.Warp(transform.position);
                agent.nextPosition = transform.position - Vector3.up * _spawnHeightOffset;
                agent.velocity = Vector3.zero;
                agent.ResetPath();
            }
        }
    }

    private void StopAllActions()
    {
        StopAllCoroutines();
        _isSandyTintActive = false;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        SetBossSandyGlow(false);
        if (_bossSandyScreenTint != null) _bossSandyScreenTint.SetActive(false);
        if (_playerController != null) _playerController.SetBossSandevistanDebuff(false);
        if (animator != null)
        {
            animator.SetBool("isCharging", false);
            animator.SetFloat("JumpAnimSpeed", 1f);
        }
        HaltAgent();
    }

    private void SetMoveAnim(float speed)
    {
        if (animator != null) animator.SetFloat("Speed", speed);
    }

    private void TriggerAnim(string trigger)
    {
        if (animator == null) return;
        ResetTriggers();
        animator.SetTrigger(trigger);
    }

    private void ResetTriggers()
    {
        if (animator == null) return;
        animator.ResetTrigger("Punch");
        animator.ResetTrigger("Swipe");
        animator.ResetTrigger("Roar");
        animator.ResetTrigger("JumpAttack");
        animator.ResetTrigger("Flex");
    }

    private void FaceTarget(Vector3 target, float turnSpeed)
    {
        Vector3 dir = target - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), turnSpeed * Time.deltaTime);
    }

    private void SnapFaceTarget(Vector3 target)
    {
        Vector3 dir = target - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(dir);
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
}