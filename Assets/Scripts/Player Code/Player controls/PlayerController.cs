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
    [SerializeField] private float _timeRecoveryDuration = 0.3f; // How long slow-mo tak

    [Header("Aim & Weapon Settings")]
    [SerializeField] private float _aimSpeed = 2.5f;
    [SerializeField] private LayerMask _groundLayer;
    [SerializeField] private GameObject _gunModel;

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

    public bool IsAiming
    {
        get { return _isAiming; }
    }

    // Used by the UI to show the dash cooldown bar
    public float DashCooldownTimer
    {
        get { return _dashCDTimer; }
    }

    public float DashCooldown
    {
        get { return _dashCooldown; }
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
            _gunModel.SetActive(false);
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

        // Toggle gun model visibility based on aiming state
        if (_gunModel != null)
        {
            _gunModel.SetActive(_isAiming);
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

        if (_overlayFadeCoroutine != null)
        {
            StopCoroutine(_overlayFadeCoroutine);
        }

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

        // 4. Spawn Cyber Ghost afterimages (Pass duration to sync with _ghostCount)
        DashGhost ghost = GetComponent<DashGhost>();
        if (ghost != null)
            ghost.SpawnGhosts(gameObject, _dashDuration);

        // 5. Trigger Camera FOV/Zoom Punch
        StartCoroutine(DashFovPunch());
    }

    private void EndSandevistanDash()
    {
        _isDashing = false;

        // 1. Exit Dash Pose stance immediately so player regains full locomotion control
        if (_animator != null)
            _animator.SetBool("isDashing", false);

        // 2. Smoothly restore world time speed back to 1.0f (ease-out wear off)
        if (_timeRecoveryCoroutine != null) StopCoroutine(_timeRecoveryCoroutine);
        _timeRecoveryCoroutine = StartCoroutine(SmoothRestoreTime());

        // 3. Smoothly fade out Green Tint Overlay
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

        // Ease timeScale back up to 1.0f in real unscaled seconds
        while (elapsed < _timeRecoveryDuration)
        {
            Time.timeScale = Mathf.Lerp(startScale, 1f, elapsed / _timeRecoveryDuration);
            Time.fixedDeltaTime = 0.02f * Time.timeScale; // Keep physics synced smoothly!

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        // Ensure clean hard lock at 1.0f standard speed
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

    void Look()
    {
        if (_isDashing) return;

        if (_isAiming)
        {
            // Cast a ray from the camera through the mouse position
            Ray ray = _mainCamera.ScreenPointToRay(Input.mousePosition);

            // Define an aiming plane at the player's ground height
            Plane aimPlane = new Plane(Vector3.up, new Vector3(0, transform.position.y, 0));

            if (aimPlane.Raycast(ray, out float enter))
            {
                Vector3 mouseWorldPos = ray.GetPoint(enter);

                // Calculate direction from the player toward the mouse cursor on the ground plane
                Vector3 lookDirection = mouseWorldPos - transform.position;
                lookDirection.y = 0f; // Keep rotation completely flat on the horizontal axis

                if (lookDirection != Vector3.zero)
                {
                    // Snap or smoothly rotate the player directly toward the target cursor
                    transform.rotation = Quaternion.LookRotation(lookDirection, Vector3.up);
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
            float relativeDashSpeed = _dashSpeed / Time.timeScale;
            _rb.linearVelocity = new Vector3(_dashDirection.x * relativeDashSpeed, _rb.linearVelocity.y, _dashDirection.z * relativeDashSpeed);
        }
        else
        {
            float currentSpeed = _isAiming ? _aimSpeed : _speed;
            _rb.linearVelocity = new Vector3(_skewedInput.x * currentSpeed, _rb.linearVelocity.y, _skewedInput.z * currentSpeed);
        }
    }

    private IEnumerator DashFovPunch()
    {
        if (_mainCamera == null) _mainCamera = Camera.main;
        if (_mainCamera == null) yield break;

        float elapsed = 0f;
        float halfDuration = _dashDuration * 0.5f;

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
}