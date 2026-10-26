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
        if (playerController == null || muzzlePoint == null || bulletPrefab == null) return;

        // Fires when holding Left-Click (0) ONLY WHILE player is aiming with Right-Click
        if (Input.GetMouseButton(0) && playerController.IsAiming && Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + fireRate;
            Shoot();
        }
    }

    void Shoot()
    {
        // 1. Raycast to find mouse target point on ground plane
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        Plane groundPlane = new Plane(Vector3.up, new Vector3(0, muzzlePoint.position.y, 0));

        Quaternion spawnRotation = muzzlePoint.rotation;

        if (groundPlane.Raycast(ray, out float enter))
        {
            Vector3 mouseWorldPos = ray.GetPoint(enter);
            Vector3 shootDirection = mouseWorldPos - muzzlePoint.position;
            shootDirection.y = 0f; // Keep bullet path flat horizontally

            if (shootDirection != Vector3.zero)
            {
                spawnRotation = Quaternion.LookRotation(shootDirection);
            }
        }

        // 2. Instantiate bullet with exact trajectory toward the cursor
        Instantiate(bulletPrefab, muzzlePoint.position, spawnRotation);
    }
}