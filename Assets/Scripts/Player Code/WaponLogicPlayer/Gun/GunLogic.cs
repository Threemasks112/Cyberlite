using UnityEngine;

public class GunLogic : MonoBehaviour
{
    public GameObject bulletPrefab;
    public Transform muzzlePoint;
    public float bulletForce = 500f;

    public float fireRate = 0.2f;
    private float nextFireTime = 0f;

    public PlayerController playerController;

    void Update()
    {
        if (Input.GetMouseButton(0) && playerController != null && playerController.IsAiming && Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + fireRate;
            Shoot();
        }
    }

    void Shoot()
    {
        GameObject bullet = Instantiate(bulletPrefab, muzzlePoint.position, muzzlePoint.rotation);
        Rigidbody rb = bullet.GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.AddForce(muzzlePoint.forward * bulletForce);
        }
    }
}