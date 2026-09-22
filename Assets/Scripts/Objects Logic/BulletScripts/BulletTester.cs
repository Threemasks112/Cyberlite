using UnityEngine;

public class BulletTester : MonoBehaviour
{
    public float lifeTime = 10f;
    public float speed = 40f;
    private Rigidbody rb;


    void Start()
    {
        rb = GetComponent<Rigidbody>();

        rb.linearVelocity = transform.forward * speed;

        Destroy(gameObject, lifeTime);

    }


    void OnCollisionEnter(Collision collision)
    {   
        //Debug.Log("Bullet hit: " + collision.gameObject.name);
        Destroy(gameObject);
    }
}