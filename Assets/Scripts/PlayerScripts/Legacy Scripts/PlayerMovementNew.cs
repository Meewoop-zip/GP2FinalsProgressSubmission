using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovementNew : MonoBehaviour
{

    BoxCollider2D playerCollider;

    [Header("Movement")]
    bool isFacingRight = true;
    public Rigidbody2D rb;
    public float moveSpeed = 5f;
    float horizontalMovement;

    [Header("Jumping")]
    public float jumpForce = 10f;
    public int maxJumps = 1;
    int jumpsRemaining;

    bool holdJumpButton;
    float lastJumpTime;
    public float jumpCooldown = 0.2f; 


    [Header("GroundCheck")]
    public Transform groundCheckPos;
    public Vector2 groundCheckSize = new Vector2(0.5f, 0.05f);
    public LayerMask groundLayer;
    bool isGrounded;

    [Header("WallCheck")]
    public Transform wallCheckPos;
    public Vector2 wallCheckSize = new Vector2(0.5f, 0.05f);
    public LayerMask wallLayer;

    [Header("WallJump")]

    public Vector2 wallJumpPower = new Vector2(5f, 10f);
    public float wallSlideSpeed = 2f;
    float wallJumpDirection;
    float wallJumpTime = 0.5f;
    float wallJumpDuration;
    bool isWallSliding;
    bool isWallJumping;



    [Header("Gravity")]
    public float baseGravityScale = 1f;
    public float fallMultiplier = 2.5f;
    public float maxFallSpeed = 2f;


    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<BoxCollider2D>();
        jumpsRemaining = maxJumps;
    }

    void Update()
    {
        
        HandleGroundCheck();
        HandleGravity();
        HandleWallSlide();
        HandleWallJump();
        Flip();
        
        Debug.Log($"isGrounded: {isGrounded}");


        if (!isWallJumping)
        {
            rb.linearVelocity = new Vector2(horizontalMovement * moveSpeed, rb.linearVelocity.y);
            Flip();
        }
    }

    public void Move(InputAction.CallbackContext context)
    {
        horizontalMovement = context.ReadValue<Vector2>().x;
    }



    public void Jump(InputAction.CallbackContext context)
    {
        //Jumping logic. Allows for double jumps and resets jump count when grounded.
        
        if (jumpsRemaining > 0)
        {
            if (context.performed) //Intended to be used for jumping. Fixed hieght when jump button is pressed or held down.
            {
                
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
                jumpsRemaining--;

                Debug.Log("Jump Count: " + jumpsRemaining); 
            }

        }

        //Wall jump logic. Allows for wall jumping when the player is sliding down a wall.
        if (context.performed && wallJumpDuration > 0f)         
        {
            isWallJumping = true;
            rb.linearVelocity = new Vector2(wallJumpDirection * wallJumpPower.x, wallJumpPower.y); //Jumps away from the wall in the opposite direction of the wall jump. Can be adjusted to make it jump further or closer to the wall.
            Invoke(nameof(CancelWallJump), wallJumpTime + 0.1f); //Cancels the wall jump after a short duration to prevent the player from sticking to the wall. Can be adjusted to make it longer or shorter.

            //Force Flip
            
            if(transform.localScale.x != wallJumpDirection) //Flips the player to face the direction of the wall jump. Can be removed if not needed.
            {
                isFacingRight = !isFacingRight;
                Vector3 localScale = transform.localScale;
                localScale.x = -1f;
                transform.localScale = localScale;
            }
            

        }



    }

    private void Flip()
    {
        if (isFacingRight & horizontalMovement < 0 || !isFacingRight & horizontalMovement > 0)
        {
            isFacingRight = !isFacingRight;
            Vector3 localScale = transform.localScale;
            localScale.x *= -1f;
            transform.localScale = localScale;
        }
    }

    private void HandleGroundCheck()
    {
        if(Physics2D.OverlapBox(groundCheckPos.position, groundCheckSize, 0f, groundLayer))
        {
            
            if (!isGrounded)
            {
                isGrounded = true;
                jumpsRemaining = maxJumps;

            }
        }
        else
        {
            isGrounded = false;
        }

    }

    private bool HandleWallCheck()
    {
         return Physics2D.OverlapBox(wallCheckPos.position, wallCheckSize, 0f, wallLayer);
    }
    private void HandleWallSlide()
    {
        if (!isGrounded & HandleWallCheck() & horizontalMovement != 0)
        {
            isWallSliding = true;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, -wallSlideSpeed)); //Caps the downward speed of the player when sliding down a wall. Can be adjusted to make it faster or slower.
        }
        else
        {
            isWallSliding = false;
        }
    }

    private void HandleWallJump()
    {
        if (isWallSliding)
        {
            isWallJumping = false;
            wallJumpDirection = -transform.localScale.x;
            wallJumpDuration = wallJumpTime;

            CancelInvoke(nameof(CancelWallJump));
        }
        else if(wallJumpDuration > 0f)
        {
            wallJumpDuration -= Time.deltaTime;
        }
    }

    private void CancelWallJump()
    {
         isWallJumping = false;
    }
    private void HandleGravity()
    {
        if (rb.linearVelocity.y < 1)
        {
            rb.gravityScale = Mathf.Lerp(rb.gravityScale, baseGravityScale * fallMultiplier, Time.deltaTime * 5f);
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, -maxFallSpeed));
        }
        else
        {
            rb.gravityScale = baseGravityScale;
        }
    }




    public void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(groundCheckPos.position, groundCheckSize);

        Gizmos.color = Color.blue;
        Gizmos.DrawWireCube(wallCheckPos.position, wallCheckSize);
    }
}
