using UnityEngine;

public class GunLogic : MonoBehaviour
{
    public GameObject bulletPrefab;
    public Transform muzzlePoint;
    public float fireRate = 0.2f;
    private float nextFireTime = 0f;

    public PlayerController playerController;

    void Update()
{
    // Safety check for assigned references in Inspector
    if (playerController == null || muzzlePoint == null || bulletPrefab == null) return;

    // Fires when holding Left-Click (0) ONLY WHILE player is aiming with Right-Click (IsAiming)
    if (Input.GetMouseButton(0) && playerController.IsAiming && Time.time >= nextFireTime)
    {
        nextFireTime = Time.time + fireRate;
        Shoot();
    }
}

    void Shoot()
    {
        // Instantiating the bullet with muzzle position and rotation
        // Bullet.cs handles velocity automatically in its Start() method
        Instantiate(bulletPrefab, muzzlePoint.position, muzzlePoint.rotation);
    }
}