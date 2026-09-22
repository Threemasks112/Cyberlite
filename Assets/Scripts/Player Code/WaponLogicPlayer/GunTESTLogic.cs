using UnityEngine;

public class GunTESTLogic : MonoBehaviour
{
    public GameObject bulletPrefab;
    public Transform muzzlePoint;
    public float bulletForce = 500f;
    //public GameObject muzzleFlashVFX;

    

    

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Shoot();
        }
    }

    void Shoot()
    {
        //audioSource.Play();
        
        GameObject bullet = Instantiate(bulletPrefab, muzzlePoint.position, muzzlePoint.rotation);

        Rigidbody rb = bullet.GetComponent<Rigidbody>();
        rb.AddForce(muzzlePoint.forward * bulletForce);

        
        //if (muzzleFlashVFX != null)
        //    Instantiate(muzzleFlashVFX, muzzlePoint.position, muzzlePoint.rotation);
    }
}