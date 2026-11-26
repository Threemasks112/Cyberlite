using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] private CharacterController _controller;
    [SerializeField] private float _speed = 5f;
    [SerializeField] private float _turnSpeed = 720f;
    [SerializeField] private float _gravity = -25f;

    [Header("Dash Settings")]
    [SerializeField] private float _dashSpeed = 25f;
    [SerializeField] private float _dashDuration = 0.35f; 
    [SerializeField] private float _dashCooldown = 1f;

    [Header("Sandevistan (Slow Motion & FX)")]
    [SerializeField] private float _sandevistanTimeScale = 0.25f;
    [SerializeField] private GameObject _greenTintOverlay;
    [SerializeField] private float _tintFadeOutDuration = 0.4f;
    [SerializeField] private float _timeRecoveryDuration = 0.3f;

    [Header("Aim & Weapon Settings")]
    [SerializeField] private float _aimSpeed = 2.5f;
    [SerializeField] private float _aimTurnSpeed = 22f;
    [SerializeField] private float _minAimDistance = 0.6f;
    [SerializeField] private LayerMask _groundLayer;
    [SerializeField] private GameObject _gunModel;
    [SerializeField] private Transform _muzzlePoint;

    [Header("Animation")]
    [SerializeField] private Animator _animator;

    [Header("Juice / Camera Effects")]
    [SerializeField] private Camera _mainCamera;
    [SerializeField] private float _dashFovKick = 68f;
    [SerializeField] private float _normalFov = 60f;

    private Vector3 _Input;
    private Vector3 _skewedInput;
    private Vector3 _dashDirection;
    private float _verticalVelocity;

    private bool _isDashing = false;
    private float _dashTimer = 0f;
    private float _dashCDTimer = 0f;

    private bool _isAiming = false;
    private bool _isPaused = false;
    private bool _isInputLocked = false;
    private bool _isRestoringTime = false;

    private Coroutine _overlayFadeCoroutine;
    private Coroutine _timeRecoveryCoroutine;
    private readonly List<Renderer> _gunRenderers = new List<Renderer>();

    // Boss Sandevistan suppression state
    private bool _isSandevistanSuppressed = false;
    private float _externalSpeedMultiplier = 1f;

    public bool IsAiming
    {
        get { return enabled && !_isPaused && !_isInputLocked && _isAiming; }
    }

    public bool IsPaused
    {
        get { return _isPaused; }
    }

    public bool IsRestoringTime
    {
        get { return _isRestoringTime; }
    }

    public float DashCooldownTimer
    {
        get { return _dashCDTimer; }
    }

    public float DashCooldown
    {
        get { return _dashCooldown; }
    }

    public float MoveSpeed
    {
        get { return _speed; }
    }

    public float DashSpeed
    {
        get { return _dashSpeed; }
    }

    public float DashDuration
    {
        get { return _dashDuration; }
    }

    public void SetPaused(bool paused)
    {
        _isPaused = paused;
        if (_isPaused)
        {
            _isAiming = false;
            if (_animator != null)
            {
                _animator.SetBool("isAiming", false);
                _animator.SetBool("isRunning", false);
            }
            for (int i = 0; i < _gunRenderers.Count; i++)
            {
                if (_gunRenderers[i] != null)
                {
                    _gunRenderers[i].enabled = false;
                }
            }
        }
    }

    public void SetInputLocked(bool locked)
    {
        _isInputLocked = locked;
        if (_isInputLocked)
        {
            _Input = Vector3.zero;
            _skewedInput = Vector3.zero;
            _isAiming = false;

            ForceResetSandevistanFX();

            if (_animator != null)
            {
                _animator.SetBool("isAiming", false);
                _animator.SetBool("isRunning", false);
                _animator.SetBool("isDashing", false);
                _animator.SetFloat("MoveX", 0f);
                _animator.SetFloat("MoveZ", 0f);
            }

            for (int i = 0; i < _gunRenderers.Count; i++)
            {
                if (_gunRenderers[i] != null)
                {
                    _gunRenderers[i].enabled = false;
                }
            }
        }
    }

    private void ForceResetSandevistanFX()
    {
        _isDashing = false;
        _dashTimer = 0f;

        if (_overlayFadeCoroutine != null)
        {
            StopCoroutine(_overlayFadeCoroutine);
            _overlayFadeCoroutine = null;
        }

        if (_timeRecoveryCoroutine != null)
        {
            StopCoroutine(_timeRecoveryCoroutine);
            _timeRecoveryCoroutine = null;
        }

        _isRestoringTime = false;

        if (!_isPaused)
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }

        if (_greenTintOverlay != null)
        {
            Image tintImage = _greenTintOverlay.GetComponent<Image>();
            if (tintImage != null)
            {
                Color c = tintImage.color;
                c.a = 0.4f;
                tintImage.color = c;
            }
            _greenTintOverlay.SetActive(false);
        }
    }

    // Upgrade hooks used by UpgradeManager
    public void AddMoveSpeed(float amount)
    {
        _speed += amount;
        _aimSpeed += amount * 0.5f;
    }

    public void AddDashSpeed(float amount)
    {
        _dashSpeed += amount;
    }

    public void AddDashDuration(float amount)
    {
        _dashDuration += amount;
    }

    public void ReduceDashCooldown(float amount)
    {
        _dashCooldown = Mathf.Max(0.1f, _dashCooldown - amount);
    }

    public void ReduceActiveDashCooldown(float amount)
    {
        if (amount <= 0f || _dashCDTimer <= 0f) return;
        _dashCDTimer = Mathf.Max(0f, _dashCDTimer - amount);
    }

    public void SetBossSandevistanDebuff(bool active, float speedMultiplier = 0.5f)
    {
        _isSandevistanSuppressed = active;
        _externalSpeedMultiplier = active ? Mathf.Clamp(speedMultiplier, 0.1f, 1f) : 1f;

        if (_animator != null)
        {
            _animator.speed = active ? Mathf.Lerp(0.55f, 1f, _externalSpeedMultiplier) : 1f;
        }
    }

    public void OnPlayerDeath()
    {
        _isAiming = false;
        _isDashing = false;
        _isPaused = false;
        _isInputLocked = false;
        _isRestoringTime = false;
        _isSandevistanSuppressed = false;
        _externalSpeedMultiplier = 1f;
        StopAllCoroutines();

        if (_animator != null)
        {
            _animator.speed = 1f;
        }

        if (_greenTintOverlay != null)
        {
            _greenTintOverlay.SetActive(false);
        }

        for (int i = 0; i < _gunRenderers.Count; i++)
        {
            if (_gunRenderers[i] != null)
            {
                _gunRenderers[i].enabled = false;
            }
        }

        enabled = false;
    }

    void Start()
    {
        if (_animator == null)
        {
            _animator = GetComponentInChildren<Animator>();
        }

        if (_controller == null)
        {
            _controller = GetComponent<CharacterController>();
        }

        if (_mainCamera == null)
        {
            _mainCamera = Camera.main;
        }

        if (_gunModel != null)
        {
            _gunModel.SetActive(true);

            foreach (Renderer r in _gunModel.GetComponentsInChildren<Renderer>(true))
            {
                if (r.enabled)
                {
                    _gunRenderers.Add(r);
                    r.enabled = false;
                }
            }
        }
    }

    void Update()
    {
        bool levelUpOpen = GameMaster.Instance != null
            && GameMaster.Instance.levelUpScreen != null
            && GameMaster.Instance.levelUpScreen.activeInHierarchy;

        if (_isPaused || PauseMenu.IsPaused || levelUpOpen || Time.timeScale <= 0f)
        {
            if (_isDashing)
            {
                _isDashing = false;
                if (_animator != null) _animator.SetBool("isDashing", false);
                if (_greenTintOverlay != null) _greenTintOverlay.SetActive(false);
            }
            return;
        }

        HandleDashTimers();
        GatherInput();
        Look();
        Move();
    }

    void HandleDashTimers()
    {
        if (_dashCDTimer > 0)
            _dashCDTimer -= Time.unscaledDeltaTime;

        if (_isDashing)
        {
            _dashTimer -= Time.unscaledDeltaTime;
            if (_dashTimer <= 0)
            {
                EndSandevistanDash();
            }
        }
    }

    void GatherInput()
    {
        if (_isInputLocked)
        {
            _Input = Vector3.zero;
            _skewedInput = Vector3.zero;
            _isAiming = false;
            return;
        }

        if (_isDashing) return;

        _isAiming = Input.GetMouseButton(1);
        if (_animator != null) _animator.SetBool("isAiming", _isAiming);

        for (int i = 0; i < _gunRenderers.Count; i++)
        {
            if (_gunRenderers[i] != null)
            {
                _gunRenderers[i].enabled = _isAiming;
            }
        }

        _Input = new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical"));

        if (_Input.sqrMagnitude < 0.01f)
        {
            _Input = Vector3.zero;
            _skewedInput = Vector3.zero;

            if (_animator != null) _animator.SetBool("isRunning", false);
        }
        else
        {
            _Input = _Input.normalized;
            var matrix = Matrix4x4.Rotate(Quaternion.Euler(0, 45, 0));
            _skewedInput = matrix.MultiplyPoint3x4(_Input);

            if (_animator != null) _animator.SetBool("isRunning", true);
        }

        if (_isAiming && _animator != null)
        {
            Vector3 localMove = transform.InverseTransformDirection(_skewedInput);
            _animator.SetFloat("MoveX", localMove.x, 0.1f, Time.unscaledDeltaTime);
            _animator.SetFloat("MoveZ", localMove.z, 0.1f, Time.unscaledDeltaTime);
        }

        // Trigger Sandevistan Dash on Shift key (blocked if Boss Sandevistan debuff is active)
        if (!_isAiming && !_isSandevistanSuppressed && _dashCDTimer <= 0 && _skewedInput != Vector3.zero && Input.GetKeyDown(KeyCode.LeftShift))
        {
            StartSandevistanDash();
        }
    }

    private void StartSandevistanDash()
    {
        _isDashing = true;
        _dashTimer = _dashDuration;
        _dashCDTimer = _dashCooldown;
        _dashDirection = _skewedInput;

        if (_dashDirection != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(_dashDirection, Vector3.up);
        }

        if (_overlayFadeCoroutine != null) StopCoroutine(_overlayFadeCoroutine);
        if (_timeRecoveryCoroutine != null)
        {
            StopCoroutine(_timeRecoveryCoroutine);
            _isRestoringTime = false;
        }

        Time.timeScale = _sandevistanTimeScale;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;

        if (_greenTintOverlay != null)
        {
            _greenTintOverlay.SetActive(true);

            Image tintImage = _greenTintOverlay.GetComponent<Image>();
            if (tintImage != null)
            {
                Color c = tintImage.color;
                c.a = 0.4f;
                tintImage.color = c;
            }
        }

        if (_animator != null)
            _animator.SetBool("isDashing", true);

        DashGhost ghost = GetComponent<DashGhost>();
        if (ghost != null)
            ghost.SpawnGhosts(gameObject, _dashDuration);

        StartCoroutine(DashFovPunch());
    }

    private void EndSandevistanDash()
    {
        _isDashing = false;

        if (_animator != null)
            _animator.SetBool("isDashing", false);

        if (_timeRecoveryCoroutine != null) StopCoroutine(_timeRecoveryCoroutine);
        _timeRecoveryCoroutine = StartCoroutine(SmoothRestoreTime());

        if (_greenTintOverlay != null)
        {
            if (_overlayFadeCoroutine != null) StopCoroutine(_overlayFadeCoroutine);
            _overlayFadeCoroutine = StartCoroutine(FadeOutGreenTint());
        }
    }

    private IEnumerator SmoothRestoreTime()
    {
        _isRestoringTime = true;
        float startScale = Time.timeScale;
        float elapsed = 0f;

        while (elapsed < _timeRecoveryDuration)
        {
            if (!_isPaused)
            {
                Time.timeScale = Mathf.Lerp(startScale, 1f, elapsed / _timeRecoveryDuration);
                Time.fixedDeltaTime = 0.02f * Time.timeScale;
                elapsed += Time.unscaledDeltaTime;
            }
            yield return null;
        }

        if (!_isPaused)
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }
        _isRestoringTime = false;
        _timeRecoveryCoroutine = null;
    }

    private IEnumerator FadeOutGreenTint()
    {
        Image tintImage = _greenTintOverlay.GetComponent<Image>();

        if (tintImage != null)
        {
            Color startColor = tintImage.color;
            float originalAlpha = startColor.a;
            float elapsed = 0f;

            while (elapsed < _tintFadeOutDuration)
            {
                float newAlpha = Mathf.Lerp(originalAlpha, 0f, elapsed / _tintFadeOutDuration);
                tintImage.color = new Color(startColor.r, startColor.g, startColor.b, newAlpha);

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            tintImage.color = new Color(startColor.r, startColor.g, startColor.b, originalAlpha);
        }

        _greenTintOverlay.SetActive(false);
    }

    private IEnumerator DashFovPunch()
    {
        if (_mainCamera == null) yield break;

        float halfDuration = _dashDuration * 0.5f;
        float elapsed = 0f;

        if (_mainCamera.orthographic)
        {
            float normalSize = _mainCamera.orthographicSize;
            float targetSize = normalSize - 0.8f;

            while (elapsed < halfDuration)
            {
                _mainCamera.orthographicSize = Mathf.Lerp(normalSize, targetSize, elapsed / halfDuration);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < halfDuration)
            {
                _mainCamera.orthographicSize = Mathf.Lerp(targetSize, normalSize, elapsed / halfDuration);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            _mainCamera.orthographicSize = normalSize;
        }
        else
        {
            while (elapsed < halfDuration)
            {
                _mainCamera.fieldOfView = Mathf.Lerp(_normalFov, _dashFovKick, elapsed / halfDuration);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < halfDuration)
            {
                _mainCamera.fieldOfView = Mathf.Lerp(_dashFovKick, _normalFov, elapsed / halfDuration);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            _mainCamera.fieldOfView = _normalFov;
        }
    }

    void Look()
    {
        if (_isDashing || _isInputLocked) return;

        if (_isAiming)
        {
            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_mainCamera == null) return;

            Ray ray = _mainCamera.ScreenPointToRay(Input.mousePosition);

            float planeY = _muzzlePoint != null ? _muzzlePoint.position.y : transform.position.y;
            Plane aimPlane = new Plane(Vector3.up, new Vector3(0f, planeY, 0f));

            if (aimPlane.Raycast(ray, out float enter))
            {
                Vector3 mouseWorldPos = ray.GetPoint(enter);
                Vector3 toMouse = mouseWorldPos - transform.position;
                toMouse.y = 0f;

                float dist = toMouse.magnitude;
                if (dist > _minAimDistance)
                {
                    Quaternion targetRot = Quaternion.LookRotation(toMouse, Vector3.up);

                    if (_muzzlePoint != null)
                    {
                        Vector3 localMuzzle = transform.InverseTransformPoint(_muzzlePoint.position);
                        float lateralOffset = localMuzzle.x;

                        if (dist > Mathf.Abs(lateralOffset) + 0.5f)
                        {
                            float angleOffset = Mathf.Asin(Mathf.Clamp(lateralOffset / dist, -0.75f, 0.75f)) * Mathf.Rad2Deg;
                            targetRot *= Quaternion.Euler(0f, -angleOffset, 0f);
                        }
                    }

                    float effectiveAimTurnSpeed = _aimTurnSpeed * _externalSpeedMultiplier;
                    float t = 1f - Mathf.Exp(-effectiveAimTurnSpeed * Time.unscaledDeltaTime);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, t);
                }
            }
        }
        else if (_skewedInput != Vector3.zero)
        {
            Quaternion rot = Quaternion.LookRotation(_skewedInput, Vector3.up);
            float effectiveTurnSpeed = _turnSpeed * _externalSpeedMultiplier;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, rot, effectiveTurnSpeed * Time.unscaledDeltaTime);
        }
    }

    void Move()
    {
        if (_controller == null || !_controller.enabled) return;

        if (_controller.isGrounded && _verticalVelocity < 0f)
        {
            _verticalVelocity = -8f;
        }
        else
        {
            _verticalVelocity += _gravity * Time.deltaTime;
        }

        Vector3 horizontalMove;
        if (_isDashing)
        {
            horizontalMove = _dashDirection * _dashSpeed * Time.unscaledDeltaTime;
        }
        else
        {
            float currentSpeed = (_isAiming ? _aimSpeed : _speed) * _externalSpeedMultiplier;
            horizontalMove = _skewedInput * currentSpeed * Time.deltaTime;
        }

        Vector3 finalMove = horizontalMove + Vector3.up * (_verticalVelocity * Time.deltaTime);
        _controller.Move(finalMove);
    }
}