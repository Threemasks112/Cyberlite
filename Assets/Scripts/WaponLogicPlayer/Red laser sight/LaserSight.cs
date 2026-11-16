using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class LaserSight : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GunLogic _gunLogic;
    [SerializeField] private Transform _laserDot; // Small glowing sphere at the hit point

    [Header("Laser Settings")]
    [SerializeField] private float _maxDistance = 30f;
    [SerializeField] private float _laserWidth = 0.02f;
    [SerializeField] private LayerMask _hitLayers = ~0;

    private LineRenderer _lineRenderer;

    private void Awake()
    {
        _lineRenderer = GetComponent<LineRenderer>();

        if (_gunLogic == null)
        {
            _gunLogic = GetComponent<GunLogic>();
        }

        _lineRenderer.useWorldSpace = true;
        _lineRenderer.positionCount = 2;
        _lineRenderer.startWidth = _laserWidth;
        _lineRenderer.endWidth = _laserWidth * 0.6f;
        _lineRenderer.enabled = false;

        if (_laserDot != null)
        {
            _laserDot.gameObject.SetActive(false);
        }
    }

    // LateUpdate runs after Animator updates the hand bone, preventing 1-frame beam lag
    private void LateUpdate()
    {
        if (_gunLogic == null || _gunLogic.playerController == null || _gunLogic.muzzlePoint == null)
        {
            DisableLaser();
            return;
        }

        if (!_gunLogic.playerController.IsAiming)
        {
            DisableLaser();
            return;
        }

        UpdateLaser();
    }

    private void UpdateLaser()
    {
        Transform muzzle = _gunLogic.muzzlePoint;
        Vector3 startPos = muzzle.position;

        // Match the exact flattened horizontal trajectory used in GunLogic.Shoot()
        Vector3 direction = muzzle.forward;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
        {
            direction = _gunLogic.playerController.transform.forward;
            direction.y = 0f;
        }
        direction.Normalize();

        Vector3 endPos = startPos + direction * _maxDistance;
        bool hitSomething = false;

        // Ignore trigger colliders (such as room spawn triggers) so the laser doesn't stop mid-air
        if (Physics.Raycast(startPos, direction, out RaycastHit hit, _maxDistance, _hitLayers, QueryTriggerInteraction.Ignore))
        {
            // Ignore any collider belonging to the Player or Gun
            if (!hit.transform.root.CompareTag("Player"))
            {
                endPos = hit.point;
                hitSomething = true;

                if (_laserDot != null)
                {
                    _laserDot.gameObject.SetActive(true);
                    // Pull slightly back toward the gun so the dot doesn't clip inside walls/enemies
                    _laserDot.position = hit.point - direction * 0.02f;
                }
            }
        }

        if (!hitSomething && _laserDot != null)
        {
            _laserDot.gameObject.SetActive(false);
        }

        _lineRenderer.enabled = true;
        _lineRenderer.SetPosition(0, startPos);
        _lineRenderer.SetPosition(1, endPos);
    }

    private void DisableLaser()
    {
        if (_lineRenderer.enabled)
            _lineRenderer.enabled = false;

        if (_laserDot != null && _laserDot.gameObject.activeSelf)
            _laserDot.gameObject.SetActive(false);
    }
}