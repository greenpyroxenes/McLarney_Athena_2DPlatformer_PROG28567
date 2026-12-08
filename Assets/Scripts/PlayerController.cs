using System.Collections;
using Unity.VisualScripting.FullSerializer;
using UnityEngine;
using UnityEngine.InputSystem;
using static PlayerController;

public class PlayerController : MonoBehaviour
{

    Rigidbody2D rb;

    [Header("Horiztonal")]
    public float moveSpeed = 5f;
    public float accelerationTime = 0.15f;
    public float decelerationTime = 0.15f;
    private float acceleration;
    private float deceleration;
    private Vector2 velocity;

    [Header("Dash")]
    public float dashSpeed = 50f;
    public bool dash;
    public float dashTime = 0.3f;
    public float gravScaleOld;

    [Header("Vertical")]
    public float apexHeight = 3f;
    public float apexTime = 0.3f;
    public float coyoteTime = 0.3f;
    private float gravity;
    private float gravity2;
    private float jumpVelocity;
    private float terminalVelocity;

    public bool doubleJump;
    public bool doubleGrav;
    bool isWalking;
    private float coyTimer = 0f;
    public bool grounded;
    public bool jumping;
    public bool coyoteTrigger = false;
    FacingDirection fd;
    BoxCollider2D coll;
    public LayerMask ground;
    public GameObject endSquare;
    Vector2 endPoint;
    Vector2 dirToEnd;
    Vector2 offset;
    LineRenderer lr;
    public enum FacingDirection
    {
        left, right
    }

    void Start()
    {
        lr = GetComponent<LineRenderer>();
        rb = GetComponent<Rigidbody2D>();
        coll = GetComponent<BoxCollider2D>();
        rb.gravityScale = 0;

        acceleration = moveSpeed / accelerationTime;
        deceleration = moveSpeed / decelerationTime;

        gravity = -2 * apexHeight / Mathf.Pow(apexTime, 2);
        gravity2 = -2 * (1.5f * apexHeight) / Mathf.Pow((apexTime * 1.5f), 2f);
        jumpVelocity = 2 * apexHeight / apexTime;
        terminalVelocity = -1.5f * jumpVelocity;
    }


    void Update()
    {
        Vector2 playerInput = new Vector2();

        if (Keyboard.current.aKey.isPressed == true || Keyboard.current.leftArrowKey.isPressed == true)
        {
            playerInput.x -= 1;
            fd = FacingDirection.left;
        }
        if (Keyboard.current.dKey.isPressed == true || Keyboard.current.rightArrowKey.isPressed == true)
        {
            playerInput.x += 1;
            fd = FacingDirection.right;
        }
        if (!Keyboard.current.anyKey.isPressed)
        {
            playerInput.x = 0;
        }
        if(Keyboard.current.leftShiftKey.wasPressedThisFrame || Keyboard.current.xKey.wasPressedThisFrame)
        {
            dash = true;
        }
        if(Keyboard.current.spaceKey.wasPressedThisFrame && grounded)
        {
            doubleJump = true;
            jumping = true;
        }
        if(doubleJump == true)
        {
            if(Keyboard.current.spaceKey.wasPressedThisFrame && grounded == false)
            {
                jumping = true;
                doubleGrav = true;
            }
        }
        if(Keyboard.current.cKey.wasPressedThisFrame)
        {
            Vector2 playerLoc = new Vector2(transform.position.x, transform.position.y);
            endPoint = coll.ClosestPoint(endSquare.transform.position);
            offset = (endPoint - playerLoc);
            dirToEnd = offset.normalized;
            Debug.DrawRay(transform.position, dirToEnd * offset.magnitude, Color.red, 3f);
        }
        if (Physics2D.BoxCast(coll.bounds.center, coll.size, 0, Vector2.down, 0.4f, ground))
        {
            grounded = true;
            coyTimer = 0;
        }
        else
        {
            grounded = false;
            coyTimer += Time.deltaTime;
            if(coyTimer < coyoteTime && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                jumping = true;
                doubleJump = true;
            }
        }

        MovementUpdate(playerInput);

    }
    void FixedUpdate()
    {
        if(grounded == false && doubleGrav == false)
        {
            velocity.y += gravity * Time.deltaTime;
            velocity.y = Mathf.Clamp(velocity.y, terminalVelocity, velocity.y);
        }
        if(grounded == false && doubleGrav == true)
        {
            velocity.y += gravity2 * Time.deltaTime;
            velocity.y = Mathf.Clamp(velocity.y, terminalVelocity, velocity.y);
            doubleJump = false;
            doubleGrav = false;
        }
        if(grounded == true)
        {
            velocity.y = 0;
        }
        if(jumping == true)
        {
            velocity.y = jumpVelocity;
            jumping = false;
        }
        if(dash == true)
        {
            StartCoroutine(Dash());
        }

        rb.linearVelocity = velocity;
    }

    private void MovementUpdate(Vector2 playerInput)
    {
        if (playerInput.x != 0)
        {
            velocity.x += playerInput.x * Time.deltaTime * acceleration;
            velocity.x = Mathf.Clamp(velocity.x, -moveSpeed, moveSpeed);
            isWalking = true;
        }
        if(playerInput.x == 0)
        {
            isWalking = false;
            velocity.x -= Mathf.MoveTowards(velocity.x, 0, deceleration * Time.deltaTime);
            velocity.x = 0;
        }
    }

    private IEnumerator Dash()
    {
        //for some reason this grav scale needs to exist despite gravity already being 0 i dont know why it just doesnt work otherwise
        gravScaleOld = rb.gravityScale;
        rb.gravityScale = 0;
        if(fd == FacingDirection.right)
        {
            velocity.x += dashSpeed;
            rb.AddForce(velocity, ForceMode2D.Force);
            yield return new WaitForSeconds(dashTime);
            dash = false;
            rb.gravityScale = gravScaleOld;
        }
        if (fd == FacingDirection.left)
        {
            velocity.x -= dashSpeed;
            rb.AddForce(velocity, ForceMode2D.Force);
            yield return new WaitForSeconds(dashTime);
            dash = false;
            rb.gravityScale = gravScaleOld;
        }
    }

    public bool IsWalking()
    {
        return isWalking;
    }
    public bool IsGrounded()
    {
        return grounded;
    }

    public FacingDirection GetFacingDirection()
    {
        return fd;
    }
}
