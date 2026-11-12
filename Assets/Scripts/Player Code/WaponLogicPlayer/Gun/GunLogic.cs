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

    void Update()
    {
        if (playerController == null || muzzlePoint == null || bulletPrefab == null) return;

        SyncMagazineSize();

        // Finish reload when the timer is done (runs even while walking/dashing)
        if (isReloading)
        {
            if (Time.time >= reloadFinishTime)
            {
                currentAmmo = magazineSize;
                isReloading = false;
            }
            return;
        }

        // Safety net: if empty without a reload running, start one
        if (currentAmmo <= 0)
        {
            StartReload();
            return;
        }

        // Manual reload on 'R' at any time (aiming or running)
        if (Input.GetKeyDown(KeyCode.R) && currentAmmo < magazineSize)
        {
            StartReload();
            return;
        }

        // Shoot only while aiming
        if (Input.GetMouseButton(0) && playerController.IsAiming && Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + GetFireRate();
            Shoot();
            currentAmmo--;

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

    void SyncMagazineSize()
    {
        int statSize = GetStatMagazineSize();
        if (statSize != magazineSize)
        {
            int difference = statSize - magazineSize;
            magazineSize = statSize;
            currentAmmo = Mathf.Clamp(currentAmmo + difference, 0, magazineSize);
        }
    }

    int GetStatMagazineSize()
    {
        return StatsManager.Instance != null ? Mathf.Max(1, StatsManager.Instance.MagazineSize) : 5;
    }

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
        Instantiate(bulletPrefab, muzzlePoint.position, muzzlePoint.rotation);
    }
}