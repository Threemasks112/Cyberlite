using UnityEngine;

public class GunAim : MonoBehaviour
{
    public Transform player; // The player the gun orbits around
    public float orbitDistance = 1.5f; // How far the gun sits from the player

    void Update()
    {
        AimGun();
    }

    void AimGun()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        Plane groundPlane = new Plane(Vector3.up, Vector3.zero);

        if (!groundPlane.Raycast(ray, out float enter))
            return;

        Vector3 mouseWorldPos = ray.GetPoint(enter);
        Vector3 direction = (mouseWorldPos - player.position).normalized;

        transform.position = player.position + direction * orbitDistance;
        transform.rotation = Quaternion.LookRotation(direction);

    // Keep gun flat
        Vector3 rot = transform.eulerAngles;
        rot.x = 0;
        rot.z = 0;
        transform.eulerAngles = rot;
    }
}