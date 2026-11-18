using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private Rigidbody _rb;
    [SerializeField] private float _speed = 5f;
    [SerializeField] private float _turnSpeed = 720f;

    [Header("Dash Settings")]
    [SerializeField] private float _dashSpeed = 25f;
    [SerializeField] private float _dashDuration = 0.35f; // Real-world duration
    [SerializeField] private float _dashCooldown = 1f;

    [Header("Sandevistan (Slow Motion & FX)")]
    [SerializeField] private float _sandevistanTimeScale = 0.25f;
    [SerializeField] private GameObject _greenTintOverlay;
    [SerializeField] private float _tintFadeOutDuration = 0.4f; // Lingering green fade time
    [SerializeField] private float _timeRecoveryDuration = 0.3f; // How long slow-mo takes to recover

    [Header("Aim & Weapon Settings")]
    [SerializeField] private float _aimSpeed = 2.5f;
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

    private bool _isDashing = false;
    private float _dashTimer = 0f;
    private float _dashCDTimer = 0f;

    private bool _isAiming = false;
    private Coroutine _overlayFadeCoroutine;
    private Coroutine _timeRecoveryCoroutine;
    private readonly List<Renderer> _gunRenderers = new List<Renderer>();

    public bool IsAiming
    {
        get { return enabled && _isAiming; }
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

    public void OnPlayerDeath()
    {
        _isAiming = false;
        _isDashing = false;
        StopAllCoroutines();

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

        if (_rb != null)
        {
            _rb.linearVelocity = Vector3.zero;
        }

        enabled = false;
    }

    void Start()
    {
        if (_animator == null)
        {
            _animator = GetComponentInChildren<Animator>();
        }

        if (_rb == null)
        {
            _rb = GetComponent<Rigidbody>();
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
        HandleDashTimers();
        GatherInput();
        Look();
    }

    private void FixedUpdate()
    {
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
        if (_isDashing) return;

        _isAiming = Input.GetMouseButton(1);
        if (_animator != null) _animator.SetBool("isAiming", _isAiming);

        // Toggle only the gun's visible meshes instead of disabling the whole GameObject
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

        // Trigger Sandevistan Dash on Shift key
        if (!_isAiming && _dashCDTimer <= 0 && _skewedInput != Vector3.zero && Input.GetKeyDown(KeyCode.LeftShift))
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
        if (_timeRecoveryCoroutine != null) StopCoroutine(_timeRecoveryCoroutine);

        // 1. Slow down global time
        Time.timeScale = _sandevistanTimeScale;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;

        // 2. Enable Green Screen Tint Overlay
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

        // 3. Trigger Animator Dash Pose Bool
        if (_animator != null)
            _animator.SetBool("isDashing", true);

        // 4. Spawn Cyber Ghost afterimages
        DashGhost ghost = GetComponent<DashGhost>();
        if (ghost != null)
            ghost.SpawnGhosts(gameObject, _dashDuration);

        // 5. Trigger Camera FOV/Zoom Punch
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
        float startScale = Time.timeScale;
        float elapsed = 0f;

        while (elapsed < _timeRecoveryDuration)
        {
            Time.timeScale = Mathf.Lerp(startScale, 1f, elapsed / _timeRecoveryDuration);
            Time.fixedDeltaTime = 0.02f * Time.timeScale;

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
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

    void Look()
    {
        if (_isDashing) return;

        if (_isAiming)
        {
            Ray ray = _mainCamera.ScreenPointToRay(Input.mousePosition);

            // Use the exact same Y-height as the muzzle/laser so there is zero camera parallax
            float planeY = _muzzlePoint != null ? _muzzlePoint.position.y : transform.position.y;
            Plane aimPlane = new Plane(Vector3.up, new Vector3(0f, planeY, 0f));

            if (aimPlane.Raycast(ray, out float enter))
            {
                Vector3 mouseWorldPos = ray.GetPoint(enter);
                Vector3 toMouse = mouseWorldPos - transform.position;
                toMouse.y = 0f;

                if (toMouse.sqrMagnitude > 0.001f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(toMouse, Vector3.up);

                    // Compensate for the right-hand gun offset so the laser passes straight through the cursor
                    if (_muzzlePoint != null)
                    {
                        Vector3 localMuzzle = transform.InverseTransformPoint(_muzzlePoint.position);
                        float lateralOffset = localMuzzle.x;
                        float dist = toMouse.magnitude;

                        if (dist > Mathf.Abs(lateralOffset) + 0.1f)
                        {
                            float angleOffset = Mathf.Asin(Mathf.Clamp(lateralOffset / dist, -0.9f, 0.9f)) * Mathf.Rad2Deg;
                            targetRot *= Quaternion.Euler(0f, -angleOffset, 0f);
                        }
                    }

                    transform.rotation = targetRot;
                }
            }
        }
        else if (_skewedInput != Vector3.zero)
        {
            var rot = Quaternion.LookRotation(_skewedInput, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, rot, _turnSpeed * Time.unscaledDeltaTime);
        }
    }

    void Move()
    {
        if (_isDashing)
        {
            _rb.linearVelocity = new Vector3(_dashDirection.x * _dashSpeed, _rb.linearVelocity.y, _dashDirection.z * _dashSpeed);
        }
        else
        {
            float currentSpeed = _isAiming ? _aimSpeed : _speed;
            _rb.linearVelocity = new Vector3(_skewedInput.x * currentSpeed, _rb.linearVelocity.y, _skewedInput.z * currentSpeed);
        }
    }
}