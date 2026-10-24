using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform _target;
    [SerializeField] private Vector3 _offset = new Vector3(-10f, 15f, -10f); // Tweak for perfect isometric framing

    void LateUpdate()
    {
        if (_target != null)
        {
            // Only update position, completely ignoring the target's rotation
            transform.position = _target.position + _offset;
        }
    }
}