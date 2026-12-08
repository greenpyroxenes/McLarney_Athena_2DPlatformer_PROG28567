using System.Collections;
using Unity.VisualScripting.FullSerializer;
using UnityEngine;
using UnityEngine.InputSystem;
using static PlayerController;

public class PlayerController : MonoBehaviour
{
    //rigid body
    Rigidbody2D rb;

    //variables for sidways movement things
    [Header("Horiztonal")]
    public float moveSpeed = 5f;
    public float accelerationTime = 0.15f;
    public float decelerationTime = 0.15f;
    private float acceleration;
    private float deceleration;
    private Vector2 velocity;

    //variables for dash
    [Header("Dash")]
    public float dashSpeed = 50f;
    public bool dash;
    public float dashTime = 0.3f;
    public float gravScaleOld;

    //Variables for jumping stuff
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

    //variable to check walking
    bool isWalking;
    //varible for coyote time
    private float coyTimer = 0f;
    public bool coyoteTrigger = false;
    //varibles for groundeness and jumping
    public bool grounded;
    public bool jumping;
    //varible for direction
    FacingDirection fd;
    //varible for collider
    BoxCollider2D coll;
    //for checking groundedness
    public LayerMask ground;
    //end point variables
    public GameObject endSquare;
    Vector2 endPoint;
    Vector2 dirToEnd;
    Vector2 offset;
    //for changing direction
    public enum FacingDirection
    {
        left, right
    }

    void Start()
    {
        //Getting components and making gravity 0
        rb = GetComponent<Rigidbody2D>();
        coll = GetComponent<BoxCollider2D>();
        rb.gravityScale = 0;
        //Setting acceleration and deceleration
        acceleration = moveSpeed / accelerationTime;
        deceleration = moveSpeed / decelerationTime;
        //Getting jump varibles set
        gravity = -2 * apexHeight / Mathf.Pow(apexTime, 2);
        gravity2 = -2 * (1.5f * apexHeight) / Mathf.Pow((apexTime * 1.5f), 2f);
        jumpVelocity = 2 * apexHeight / apexTime;
        terminalVelocity = -1.5f * jumpVelocity;
    }


    void Update()
    {
        Vector2 playerInput = new Vector2();
        //For moving the player by setting the input to -1 for left and +1 for right, arrow keys and a,d both work
        if (Keyboard.current.aKey.isPressed == true || Keyboard.current.leftArrowKey.isPressed == true)
        {
            playerInput.x -= 1;
            //for setting direction player is looking
            fd = FacingDirection.left;
        }
        if (Keyboard.current.dKey.isPressed == true || Keyboard.current.rightArrowKey.isPressed == true)
        {
            playerInput.x += 1;
            fd = FacingDirection.right;
        }
        //if no key is pressed the player stops moving
        if (!Keyboard.current.anyKey.isPressed)
        {
            playerInput.x = 0;
        }
        //Keys for dashing and setting it true for the update
        if(Keyboard.current.leftShiftKey.wasPressedThisFrame || Keyboard.current.xKey.wasPressedThisFrame)
        {
            dash = true;
        }
        //code for getting jump. when the player presses space jump will start and a double jump will become possible
        if(Keyboard.current.spaceKey.wasPressedThisFrame && grounded)
        {
            doubleJump = true;
            jumping = true;
        }
        //if double jump is possible, and space is pressed while not grounded, the jump code gets ran again and the new gravity is applied
        if(doubleJump == true)
        {
            if(Keyboard.current.spaceKey.wasPressedThisFrame && grounded == false)
            {
                jumping = true;
                doubleGrav = true;
            }
        }
        //for getting a ray to be drawn from the end point square to the player as a direction vector to show the player where to go, it lasts 3 seconds
        if(Keyboard.current.cKey.wasPressedThisFrame)
        {
            Vector2 playerLoc = new Vector2(transform.position.x, transform.position.y);
            endPoint = coll.ClosestPoint(endSquare.transform.position);
            offset = (endPoint - playerLoc);
            dirToEnd = offset.normalized;
            Debug.DrawRay(transform.position, dirToEnd * offset.magnitude, Color.red, 3f);
        }
        //using boxcast to check for groundedness
        if (Physics2D.BoxCast(coll.bounds.center, coll.size, 0, Vector2.down, 0.4f, ground))
        {
            grounded = true;
            //so coyotejump is not infinite
            coyTimer = 0;
        }
        else
        {
            //for when the player jumps so the gravity can be applied
            grounded = false;
            //if the player falls off a cliff without jumping there is a grace period that is possible, works with double jump
            coyTimer += Time.deltaTime;
            if(coyTimer < coyoteTime && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                jumping = true;
                doubleJump = true;
            }
        }
        //for updating the player movement based on the input
        MovementUpdate(playerInput);

    }
    void FixedUpdate()
    {
        //regular gravity for when the player only does one jump
        if(grounded == false && doubleGrav == false)
        {
            velocity.y += gravity * Time.deltaTime;
            //clamp to stop going through the map
            velocity.y = Mathf.Clamp(velocity.y, terminalVelocity, velocity.y);
        }
        //increased gravity for the double jump
        if(grounded == false && doubleGrav == true)
        {
            velocity.y += gravity2 * Time.deltaTime;
            velocity.y = Mathf.Clamp(velocity.y, terminalVelocity, velocity.y);
            //reseting the double jump variables
            doubleJump = false;
            doubleGrav = false;
        }
        //if the player is grounded make jumping 0
        if(grounded == true)
        {
            velocity.y = 0;
        }
        //if the player is jumping they will go to the apexheight at the time set, then jumping is false so it stops running
        if(jumping == true)
        {
            velocity.y = jumpVelocity;
            jumping = false;
        }
        //coroutine to start dashing after dash key is pressed
        if(dash == true)
        {
            StartCoroutine(Dash());
        }
        //updating the rigidbody
        rb.linearVelocity = velocity;
    }

    private void MovementUpdate(Vector2 playerInput)
    {
        //moving the player in the directions from playerinput, and adding acceleration to them, making them cap at a move speed
        if (playerInput.x != 0)
        {
            velocity.x += playerInput.x * Time.deltaTime * acceleration;
            velocity.x = Mathf.Clamp(velocity.x, -moveSpeed, moveSpeed);
            isWalking = true;
        }
        //When the player stops moving, they will gradually stop but its pretty quick
        if(playerInput.x == 0)
        {
            isWalking = false;
            velocity.x -= Mathf.MoveTowards(velocity.x, 0, deceleration * Time.deltaTime);
            velocity.x = 0;
        }
    }

    //coroutine for dash so it does not look like a teleport
    private IEnumerator Dash()
    {
        //for some reason this grav scale needs to exist despite gravity already being 0 i dont know why it just doesnt work otherwise
        gravScaleOld = rb.gravityScale;
        rb.gravityScale = 0;
        //using the direction rather than the player input as i have no idle so even if the player is standing still they will dash
        if(fd == FacingDirection.right)
        {
            //add velocity to the players dashspeed, then use add force to move them by said velocity
            velocity.x += dashSpeed;
            rb.AddForce(velocity, ForceMode2D.Force);
            //this will run until the dash time has passed
            yield return new WaitForSeconds(dashTime);
            //set dash to false and reset the gravity scale which does not matter
            dash = false;
            rb.gravityScale = gravScaleOld;
        }
        //same as right code
        if (fd == FacingDirection.left)
        {
            velocity.x -= dashSpeed;
            rb.AddForce(velocity, ForceMode2D.Force);
            yield return new WaitForSeconds(dashTime);
            dash = false;
            rb.gravityScale = gravScaleOld;
        }
    }

    //for animations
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
