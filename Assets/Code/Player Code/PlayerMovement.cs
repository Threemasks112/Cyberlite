using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    
    // KEY Movement Speed
    public float movementSpeed = 5f;
    public float gravity = -9.81f;

    // Dash Speeds
    private float dashSpeed = 20f;
    private float dashDurastion = 0.2f;
    private float dashCD = 1f;

    private CharacterController controller;
    private Vector3 velocity;

    private bool isDashing = false; 
    private float dashTimer = 0f;
    private float dashCDTimer = 0f;

    private Vector3 dashDirection;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    private void Update()
    {
        HandleDash();

        // WASD Movement
        float x = Input.GetAxis("Horizontal");   
        float z = Input.GetAxis("Vertical");     

        
        Vector3 move = new Vector3(x, 0f, z);

        if(isDashing)
        {
            controller.Move(dashDirection * dashSpeed * Time.deltaTime);
        }
        else
        {
            controller.Move(move * movementSpeed * Time.deltaTime);
        }
        

        //gravity
        if (controller.isGrounded && velocity.y < 0)
            velocity.y = -2f;

        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    private void HandleDash()
    {
        if(dashCDTimer > 0)
            dashCDTimer -= Time.deltaTime;

        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");
        Vector3 currentMove = new Vector3(x, 0f, z);

        if(!isDashing && dashCDTimer <= 0 && currentMove.magnitude > 0.1f &&
        Input.GetKeyDown(KeyCode.LeftShift))
        {
            isDashing = true;
            dashTimer = dashDurastion;
            dashCDTimer = dashCD;

            dashDirection = currentMove.normalized;
        }

        if (isDashing)
        {
            dashTimer -= Time.deltaTime;
            if(dashTimer <= 0)
                isDashing = false;
        }
    }
}
