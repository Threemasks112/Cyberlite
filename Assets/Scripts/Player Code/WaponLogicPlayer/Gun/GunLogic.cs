using UnityEngine;

public class GunLogic : MonoBehaviour
{
    public GameObject bulletPrefab;
    public Transform muzzlePoint;
    private float nextFireTime = 0f;

    private int magazineSize;
    private int currentAmmo;
    private bool isReloading;
    private float reloadFinishTime;

    // Read-only access for UI etc.
    public int CurrentAmmo => currentAmmo;
    public int MagazineSize => magazineSize;
    public float FireRate => GetFireRate();
    public bool IsReloading => isReloading;
    public float ReloadProgress => isReloading
        ? 1f - Mathf.Clamp01((reloadFinishTime - Time.time) / GetReloadTime())
        : 1f;

    public PlayerController playerController;

    void Start()
    {
        magazineSize = GetStatMagazineSize();
        currentAmmo = magazineSize;
    }

    void OnDisable()
    {
        // If the gun gets disabled mid-reload, cancel it so it doesn't get stuck
        isReloading = false;
    }

    void Update()
    {
        if (playerController == null || muzzlePoint == null || bulletPrefab == null) return;

        SyncMagazineSize();

        // Finish reload when the timer is done
        if (isReloading)
        {
            if (Time.time >= reloadFinishTime)
            {
                currentAmmo = magazineSize;
                isReloading = false;
            }
            return; // can't shoot while reloading
        }

        // Safety net: if we're ever empty without a reload running, start one
        if (currentAmmo <= 0)
        {
            StartReload();
            return;
        }

        if (Input.GetMouseButton(0) && playerController.IsAiming && Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + GetFireRate();
            Shoot();
            currentAmmo--;

            // Auto reload when the magazine is empty
            if (currentAmmo <= 0)
            {
                StartReload();
            }
        }
    }

    void StartReload()
    {
        isReloading = true;
        reloadFinishTime = Time.time + GetReloadTime();
    }

    // Keeps the gun in sync if MagazineSize gets upgraded during the run
    void SyncMagazineSize()
    {
        int statSize = GetStatMagazineSize();
        if (statSize != magazineSize)
        {
            int difference = statSize - magazineSize;
            magazineSize = statSize;
            // Give the player the extra bullets from the upgrade right away
            currentAmmo = Mathf.Clamp(currentAmmo + difference, 0, magazineSize);
        }
    }

    int GetStatMagazineSize()
    {
        return StatsManager.Instance != null ? Mathf.Max(1, StatsManager.Instance.MagazineSize) : 5;
    }

    // Seconds between shots (lower = faster). Upgrades multiply this by 0.9.
    float GetFireRate()
    {
        return StatsManager.Instance != null ? Mathf.Max(0.01f, StatsManager.Instance.FireRate) : 1f;
    }

    float GetReloadTime()
    {
        return StatsManager.Instance != null ? StatsManager.Instance.ReloadTime : 1.5f;
    }

    void Shoot()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        Plane groundPlane = new Plane(Vector3.up, new Vector3(0, muzzlePoint.position.y, 0));

        Quaternion spawnRotation = muzzlePoint.rotation;

        if (groundPlane.Raycast(ray, out float enter))
        {
            Vector3 mouseWorldPos = ray.GetPoint(enter);
            Vector3 shootDirection = mouseWorldPos - muzzlePoint.position;
            shootDirection.y = 0f; 

            if (shootDirection != Vector3.zero)
            {
                spawnRotation = Quaternion.LookRotation(shootDirection);
            }
        }

        Instantiate(bulletPrefab, muzzlePoint.position, spawnRotation);
    }
}
