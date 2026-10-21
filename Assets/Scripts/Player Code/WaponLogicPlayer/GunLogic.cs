using UnityEngine;
using System.Collections;

public class GunLogic : MonoBehaviour
{
    public GameObject bulletPrefab;
    public Transform muzzlePoint;
    //public GameObject muzzleFlashVFX; Ignore this


    private int currentAmmo;
    private bool isReloading = false; 
    private float nextFireRound = 0f;

    void Start()
    {
        currentAmmo = StatsManager.Instance.MagazineSize;
    }
    

    void Update()
    {

        if(isReloading)
            return;


        if (Input.GetMouseButton(0) && Time.time >= nextFireRound)
        {
            if(currentAmmo > 0)
            {
                Shoot();
                currentAmmo--;

                nextFireRound = Time.time + StatsManager.Instance.FireRate;
            }
            else
            {
                StartCoroutine(Reload());
            }
        }
    }

    void Shoot()
    {
        //audioSource.Play(); Ignore This
        
        GameObject bullet = Instantiate(bulletPrefab, muzzlePoint.position, muzzlePoint.rotation);

        Bullet bulletScript = bullet.GetComponent<Bullet>();

        if (bulletScript != null)
        {
            bulletScript.damage = StatsManager.Instance.Damage;

            bulletScript.criticalChance = StatsManager.Instance.CriticalChance;
            
            bulletScript.criticalDamageMultiplyer = StatsManager.Instance.CriticalDamageMultiplyer;
        }

        Rigidbody rb = bullet.GetComponent<Rigidbody>();
        
        if(rb != null)
        {
             rb.AddForce(muzzlePoint.forward * StatsManager.Instance.BulletForce);
        }
       
       Debug.Log("SHOT! Ammo: " + currentAmmo);

        
        //if (muzzleFlashVFX != null) Ignore This
        //    Instantiate(muzzleFlashVFX, muzzlePoint.position, muzzlePoint.rotation); Ignore This
    }

    IEnumerator Reload()
    {
        isReloading = true;
       
        Debug.Log("Reloading...");

        yield return new WaitForSeconds(StatsManager.Instance.ReloadTime);

        currentAmmo = StatsManager.Instance.MagazineSize;
        isReloading = false;

        Debug.Log("Reload Compleate");

    }
}