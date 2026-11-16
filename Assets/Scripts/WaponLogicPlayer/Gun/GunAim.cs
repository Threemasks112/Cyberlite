using UnityEngine;

public class GunAim : MonoBehaviour
{
    public Transform player; // The player the gun orbits around
    public float orbitDistance = 1.5f; // How far the gun sits from the player

    void Update()
    {
        if (player == null) return;
        AimGun();
    }

    void AimGun()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);

        // Target an aim plane aligned directly to the player's Y position
        Plane groundPlane = new Plane(Vector3.up, new Vector3(0, player.position.y, 0));

        if (!groundPlane.Raycast(ray, out float enter))
            return;

        Vector3 mouseWorldPos = ray.GetPoint(enter);

        // Calculate horizontal direction only
        Vector3 direction = (mouseWorldPos - player.position);
        direction.y = 0f; // Lock Y axis to keep aiming completely flat
        direction.Normalize();

        if (direction != Vector3.zero)
        {
            // Position gun around player at height
            transform.position = player.position + direction * orbitDistance;

            // Rotate gun/muzzle cleanly on Y-axis toward cursor
            transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
        }
    }
}