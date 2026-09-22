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

    private Vector3 _Input;
    private Vector3 _skewedInput;
    private Vector3 _dashDirection;

    private bool _isDashing = false;
    private float _dashTimer = 0f;
    private float _dashCDTimer = 0f;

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
                _isDashing = false;
        }
    }

    void GatherInput()
    {
        // Lock input gathering while dashing so the player commits to the move
        if (_isDashing) return;

        _Input = new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical"));

        if (_Input.sqrMagnitude < 0.01f)
        {
            _Input = Vector3.zero;
            _skewedInput = Vector3.zero;
        }
        else
        {
            _Input = _Input.normalized;
            var matrix = Matrix4x4.Rotate(Quaternion.Euler(0, 45, 0));
            _skewedInput = matrix.MultiplyPoint3x4(_Input);
        }

        // Dash Trigger via Left Shift
        if (_dashCDTimer <= 0 && _skewedInput != Vector3.zero && Input.GetKeyDown(KeyCode.LeftShift))
        {
            _isDashing = true;
            _dashTimer = _dashDuration;
            _dashCDTimer = _dashCooldown;
            _dashDirection = _skewedInput;
        }
    }

    void Look()
    {
        if (_isDashing || _skewedInput == Vector3.zero) return;

        var rot = Quaternion.LookRotation(_skewedInput, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, rot, _turnSpeed * Time.deltaTime);
    }

    void Move()
    {
        if (_isDashing)
        {
            _rb.linearVelocity = new Vector3(_dashDirection.x * _dashSpeed, _rb.linearVelocity.y, _dashDirection.z * _dashSpeed);
        }
        else
        {
            _rb.linearVelocity = new Vector3(_skewedInput.x * _speed, _rb.linearVelocity.y, _skewedInput.z * _speed);
        }
    }
}