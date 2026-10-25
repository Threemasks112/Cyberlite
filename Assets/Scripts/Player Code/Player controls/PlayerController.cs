using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private Rigidbody _rb;
    [SerializeField] private float _speed = 5;
    [SerializeField] private float _turnSpeed = 720;

    [Header("Dash Settings")]
    [SerializeField] private float _dashSpeed = 20f;
    [SerializeField] private float _dashDuration = 0.2f;
    [SerializeField] private float _dashCooldown = 1f;

    [Header("Aim Settings")]
    [SerializeField] private float _aimSpeed = 2.5f;
    [SerializeField] private LayerMask _groundLayer;

    [Header("Animation")]
    [SerializeField] private Animator _animator;

    private Vector3 _Input;
    private Vector3 _skewedInput;
    private Vector3 _dashDirection;

    private bool _isDashing = false;
    private float _dashTimer = 0f;
    private float _dashCDTimer = 0f;

    private bool _isAiming = false;

    public bool IsAiming
    {
        get { return _isAiming; }
    }

    void Start()
    {
        if (_animator == null)
        {
            _animator = GetComponentInChildren<Animator>();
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
            _dashCDTimer -= Time.deltaTime;

        if (_isDashing)
        {
            _dashTimer -= Time.deltaTime;
            if (_dashTimer <= 0)
            {
                _isDashing = false;
                if (_animator != null) _animator.SetBool("isDashing", false);
            }
        }
    }

    void GatherInput()
    {
        if (_isDashing) return;

        _isAiming = Input.GetMouseButton(1);
        if (_animator != null) _animator.SetBool("isAiming", _isAiming);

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
            _animator.SetFloat("MoveX", localMove.x, 0.1f, Time.deltaTime);
            _animator.SetFloat("MoveZ", localMove.z, 0.1f, Time.deltaTime);
        }

        if (!_isAiming && _dashCDTimer <= 0 && _skewedInput != Vector3.zero && Input.GetKeyDown(KeyCode.LeftShift))
        {
            _isDashing = true;
            _dashTimer = _dashDuration;
            _dashCDTimer = _dashCooldown;
            _dashDirection = _skewedInput;

            if (_animator != null) _animator.SetBool("isDashing", true);
        }
    }

    void Look()
    {
        if (_isDashing) return;

        if (_isAiming)
        {
            // 1. Cast ray from mouse cursor
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);

            // 2. Mathematical ground plane at player height (never fails, no ground layer needed!)
            Plane aimPlane = new Plane(Vector3.up, new Vector3(0, transform.position.y, 0));

            if (aimPlane.Raycast(ray, out float enter))
            {
                Vector3 mouseWorldPos = ray.GetPoint(enter);

                // 3. Turn character toward mouse position
                Vector3 lookDirection = mouseWorldPos - transform.position;
                lookDirection.y = 0f; // Keep rotation strictly flat on the ground

                if (lookDirection != Vector3.zero)
                {
                    transform.rotation = Quaternion.LookRotation(lookDirection);
                }
            }
        }
        else if (_skewedInput != Vector3.zero)
        {
            // Normal movement turning when not aiming
            var rot = Quaternion.LookRotation(_skewedInput, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, rot, _turnSpeed * Time.deltaTime);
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