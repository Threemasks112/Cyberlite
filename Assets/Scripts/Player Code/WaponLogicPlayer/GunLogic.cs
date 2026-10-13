using UnityEngine;
using System.Collections;

public class GunLogic : MonoBehaviour
{
    public GameObject bulletPrefab;
    public Transform muzzlePoint;
    //public GameObject muzzleFlashVFX; Ignore this

    [Header ("Gun Stats")]
    public int MagazineSize = 5;
    public float fireRate = 1f;
    public float reloadTime = 2f;
    public float bulletForce = 500f; 

    private int currentAmmo;
    private bool isReloading = false; 
    private float nextFireRound = 0f;

    void Start()
    {
        currentAmmo = MagazineSize;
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

                nextFireRound = Time.time + fireRate;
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

        Rigidbody rb = bullet.GetComponent<Rigidbody>();
        
        if(rb != null)
        {
             rb.AddForce(muzzlePoint.forward * bulletForce);
        }
       
       Debug.Log("SHOT! Ammo: " + currentAmmo);

        
        //if (muzzleFlashVFX != null) Ignore This
        //    Instantiate(muzzleFlashVFX, muzzlePoint.position, muzzlePoint.rotation); Ignore This
    }

    IEnumerator Reload()
    {
        isReloading = true;
       
        Debug.Log("Reloading...");

        yield return new WaitForSeconds(reloadTime);

        currentAmmo = MagazineSize;
        isReloading = false;

        Debug.Log("Reload Compleate");

    }
}