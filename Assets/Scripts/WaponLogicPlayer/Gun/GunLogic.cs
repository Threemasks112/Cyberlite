using UnityEngine;
using UnityEngine.Audio;

public class GunLogic : MonoBehaviour
{
    public GameObject bulletPrefab;
    public Transform muzzlePoint;
    private float nextFireTime = 0f;

    private int magazineSize;
    private int currentAmmo;
    private bool isReloading;
    private float reloadFinishTime;

    public int CurrentAmmo => currentAmmo;
    public int MagazineSize => magazineSize;
    public float FireRate => GetFireRate();
    public bool IsReloading => isReloading;
    public float ReloadProgress => isReloading
        ? 1f - Mathf.Clamp01((reloadFinishTime - Time.time) / GetReloadTime())
        : 1f;

    public PlayerController playerController;

    [Header("Sound Effects")]
    public AudioClip shootSound;
    public AudioClip reloadSound;
    [Tooltip("Drag the SFX group from MasterMixer here so the Sound Effects slider controls these sounds.")]
    public AudioMixerGroup sfxGroup;
    [Range(0f, 1f)] public float shootVolume = 0.8f;
    [Range(0f, 1f)] public float reloadVolume = 1f;
    [Tooltip("Small random pitch change per shot so rapid fire doesn't sound repetitive.")]
    [Range(0f, 0.3f)] public float shootPitchVariation = 0.08f;

    private AudioSource audioSource;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        if (sfxGroup != null) audioSource.outputAudioMixerGroup = sfxGroup;
    }

    void Start()
    {
        magazineSize = GetStatMagazineSize();
        currentAmmo = magazineSize;
    }

    // LateUpdate runs after Animator updates the hand bone, matching LaserSight's exact frame
    void LateUpdate()
    {
        if (playerController == null || muzzlePoint == null || bulletPrefab == null) return;

        SyncMagazineSize();

        if (isReloading)
        {
            if (Time.time >= reloadFinishTime)
            {
                currentAmmo = magazineSize;
                isReloading = false;
            }
            return;
        }

        if (currentAmmo <= 0)
        {
            StartReload();
            return;
        }

        if (Input.GetKeyDown(KeyCode.R) && currentAmmo < magazineSize)
        {
            StartReload();
            return;
        }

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

        if (reloadSound != null)
        {
            audioSource.pitch = 1f;
            audioSource.PlayOneShot(reloadSound, reloadVolume);
        }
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
        Vector3 flatForward = Vector3.ProjectOnPlane(muzzlePoint.forward, Vector3.up);
        if (flatForward.sqrMagnitude < 0.001f)
        {
            flatForward = Vector3.ProjectOnPlane(playerController.transform.forward, Vector3.up);
        }

        Quaternion flatRotation = Quaternion.LookRotation(flatForward.normalized, Vector3.up);
        Instantiate(bulletPrefab, muzzlePoint.position, flatRotation);

        if (shootSound != null)
        {
            audioSource.pitch = 1f + Random.Range(-shootPitchVariation, shootPitchVariation);
            audioSource.PlayOneShot(shootSound, shootVolume);
        }
    }
}