using Unity.VisualScripting;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    private Rigidbody2D rb;
    private Animator anim;

    private float health = 100; //Player health, when 0 player dies game over or something
    //BASIC MOVEMENT VARIABLES//
    float moveInput;
    public float moveSpeed = 5f; //Speed the palyer moves left and right
    public float footstepInterval = 0.5f; // Interval between footstep sounds
    private float footstepTimer = 0f; // Timer for footstep sounds
    //END BASIC MOVEMENT VARIABLES//
    //START DASH VARIABLES//
    public float dashSpeed; //Speed player dashes in. Varies for horizontal / Vertical
    public float horizontalDashSpeed = 15f; //Speed player dashes horizontally
    public float verticalDashSpeed = 10f; //Speed player dashes vertically
    public float dashDuration = 0.15f; //Duration of the dash in seconds
    public float doubleTapTime = .25f; //Time window for double tap input to trigger dash
    private float dashTimer; //Timer for dash duration. when > 0 player is dashing and cant move
    private float lastLeftPress = -1f; //Time of last left key press
    private float lastRightPress = -1f; //Time of last right key press
    private float lastUpPress = -1f; //Time of last up key press
    private float lastDownPress = -1f; //Time of last down key press
    private Vector2 dashDirection; //Direction player dashes in, set by double tap input
    //END DASH VARIABLES//
    //START KNOCKBACK VARIABLES//
    private float KnockbackDirectionX; // Direction player is pushed when hit by hazard / enemy X
    private float KnockbackDirectionY; // Direction player is pushed when hit by hazard / enemy Y
    public float knockbackTimer = 0f; //Time player is knocked back and cant move after being hit by hazard / enemy
    public float KnockBackForce = 5f; //Force applied when hit by hazard / enemy
    //END KNOCKBACKVARIABLES//
    //START WALLSLIDE VARIABLES//
    public float wallSlideSpeed = 2f;
    //END WALLSLIDE VARIABLES
    //START JUMP VARIABLES//
    public float jumpForce = 5f; //Force applied when player jumps
    private int thisJump = 2; //Number of possible player jumps. used for double jump feature
    //END JUMP VARIABLES//

    //Bools used for verification checks and animation purposes;
    private bool isGrounded, isDashing, isRunning, isSliding, isKnockedback, isDead, canGroundSmash;  
    private bool canDashHor, canDashVert, wallOnLeft, wallOnRight;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();

    }

    // Update is called once per frame
    void Update()
    {
        if (HandleHealthCheck()) return;
        if (HandleKnockbackCheck()) return;
        if (HandleDashCheck()) return;
        HandleInput();
        HandleWallSlide();
    }


    void OnTriggerEnter2D(Collider2D other)
    {
        //Ground check used for jump feature and animation purposes also resets jump counter
        if (other.CompareTag("Ground") || other.CompareTag("BreakableFloor"))
        {
            isGrounded = true;
            anim.SetBool("isGrounded", true);
            thisJump = 2;
            canDashHor = true;
            canDashVert = true;
        }
        //hazard check used for knockback and health reduction
        if (other.CompareTag("Hazard"))
        {
            health -= 20;
            if (transform.position.x > other.transform.position.x)
                KnockbackDirectionX = 1f;
            else
                KnockbackDirectionX = -1f;
            if (transform.position.y > other.transform.position.y)
                KnockbackDirectionY = 1f;
            else
                KnockbackDirectionY = -1f;
            PushBackPlayer(KnockbackDirectionX, KnockbackDirectionY);
        }
        if (other.gameObject.CompareTag("Wall") && !isGrounded){
            isSliding = true;
            anim.SetBool("isSliding", true);
            if (thisJump <= 0)
                thisJump++;
            if (other.bounds.center.x < transform.position.x)
            {

                wallOnLeft = true;
            }
            else
            {

                wallOnRight = true;
            }
        }
        if (other.gameObject.CompareTag("BreakableFloor")){
            if (canGroundSmash)
            {
                Destroy(other.gameObject);
                canGroundSmash = false;

            }
        }
        if (other.gameObject.CompareTag("BreakableWall")){
            if (isDashing){
                Destroy(other.gameObject);
            }
        }

    }



    void OnTriggerExit2D(Collider2D other){
        if (other.CompareTag("Ground") || other.CompareTag("BreakableFloor")){
           isGrounded = false;
           anim.SetBool("isGrounded", false);
        }
        if (other.CompareTag("Wall")){
            isSliding = false;
            wallOnLeft = false;
            wallOnRight = false;
            anim.SetBool("isSliding", false);
        }
    }

    public void PushBackPlayer(float directionX, float directionY){
        PlayerAudioManager.instance.PlayHurtSound();
        PlayerAudioManager.instance.PlayPowSound();

        rb.linearVelocity = new Vector2(directionX * KnockBackForce, directionY * KnockBackForce);
        knockbackTimer = 0.5f;
    }
    //overload for pushback player. Used whne stomping enemy
    public void PushBackPlayer(float directionY){
        rb.linearVelocity = new Vector2(0f, directionY * KnockBackForce);
        }
    private void StartDash(Vector2 direction){
        if (dashTimer > 0f)
        {
            return;
        }
        PlayerAudioManager.instance.PlayDashGruntSound();
        PlayerAudioManager.instance.PlayDashSound();

        //PlayerAudioManager.instance.PlaySound(PlayerAudioManager.instance.dashSound);
        dashDirection = direction;
        dashTimer = dashDuration;

        if (direction == Vector2.up){
            dashSpeed = verticalDashSpeed;
        }
        else{
            dashSpeed = horizontalDashSpeed;
        }
    }

    private void HandleInput()
    {
        //Horizontal Movement
        moveInput = Input.GetAxisRaw("Horizontal");
        rb.linearVelocity = new Vector2(moveInput * moveSpeed, rb.linearVelocity.y);
        if (rb.linearVelocity.x < 0 && transform.localScale.x > 0){
            transform.localScale = new Vector3(transform.localScale.x * -1, transform.localScale.y, transform.localScale.z);   
            }
        else if (rb.linearVelocity.x > 0 && transform.localScale.x < 0){
             transform.localScale = new Vector3(transform.localScale.x * -1, transform.localScale.y, transform.localScale.z);   
        }
        //Dash Logic
        if (Input.GetKeyDown(KeyCode.A) && canDashHor)
        {
            
            if (Time.time - lastLeftPress <= doubleTapTime)
            {
                StartDash(Vector2.left);
                lastLeftPress = -1f;
                if (!isGrounded)
                canDashHor = false;
            }
            else
            {
                lastLeftPress = Time.time;
            }
        }

        if (Input.GetKeyDown(KeyCode.D) && canDashHor){


            if (Time.time - lastRightPress <= doubleTapTime)
            {
                StartDash(Vector2.right);
                lastRightPress = -1f;
                if (!isGrounded)
                canDashHor = false;

            }
            else
            {
                lastRightPress = Time.time;
            }
        }

        if (Input.GetKeyDown(KeyCode.W) && canDashVert)
        {
            if(Time.time - lastUpPress <= doubleTapTime)
            {
                StartDash(Vector2.up);
                lastUpPress = -1f;
                canDashVert = false;
            }
            else
            {
                lastUpPress = Time.time;
            }
        }
        if (Input.GetKeyDown(KeyCode.S))
        {
            if(Time.time - lastDownPress <= doubleTapTime)
            {
                StartDash(Vector2.down);
                canGroundSmash = true;
                lastDownPress = -1f;
            }
            else
            {
                lastDownPress = Time.time;
                canGroundSmash = false;
            }
        }
        
        //Jump Logic
        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            PlayerAudioManager.instance.PlayJumpGruntSound();
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            thisJump--;
            
        }

        //Double Jump Feature, maybe pickup item can increase this value 
        else if (Input.GetKeyDown(KeyCode.Space) && !isGrounded && thisJump > 0)
        {
            PlayerAudioManager.instance.PlayJumpGruntSound();
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            thisJump--;
        }

        //Run logic for sound and anim
        if (Mathf.Abs(rb.linearVelocity.x) > 0.01f && isGrounded)
        {
            isRunning = true;
            anim.SetBool("isRunning", true);
        }
        else 
        {
            isRunning = false;
            anim.SetBool("isRunning", false);
        }

        if (isRunning)
        {
            footstepTimer -= Time.deltaTime;
            if (footstepTimer <= 0f)
            {
                PlayerAudioManager.instance.PlayRunSound();
                footstepTimer = footstepInterval;
            }
        }
        else footstepTimer = 0f;


    }

    private bool HandleHealthCheck()
    {
        if (health <= 0)
        {
            if (!isDead)
            {
                isDead = true;

                anim.SetBool("isDead", true);

                LevelAudioManager.instance.StopOtherAudio(
                    PlayerAudioManager.instance.playerSoundEffectAudio
                );

                PlayerAudioManager.instance.PlayLoseSound();

                Invoke(nameof(PauseGame), .5f);
            }

            return true;
        }
        isDead = false;
        return false;
    }

    private bool HandleKnockbackCheck()
    {   
        if (knockbackTimer > 0f){
                knockbackTimer -= Time.deltaTime;
                isKnockedback = true;
                anim.SetBool("isKnockedback", true);
        }
        else
        {
            isKnockedback = false;
            anim.SetBool("isKnockedback", false);
        }
        return isKnockedback;
    }
    private bool HandleDashCheck()
    {

        if (dashTimer > 0)
        {
            dashTimer -= Time.deltaTime;
            rb.linearVelocity = dashDirection * dashSpeed;
            isDashing = true;
            if (dashDirection.x == -1 || dashDirection.x == 1)
                anim.SetBool("isDashingHor", true);
            else if (dashDirection.y == 1)
                anim.SetBool("isDashingVert", true);

        } 
        else 
        {
            isDashing = false;
            anim.SetBool("isDashingHor", false);
            anim.SetBool("isDashingVert", false);


        }
        return isDashing;
    }
    private void HandleWallSlide()
    {
        if (!isSliding)
        return;
        if (rb.linearVelocity.y < -wallSlideSpeed)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, - wallSlideSpeed);
        }
        if (wallOnLeft && moveInput < 0f)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }
        if (wallOnRight && moveInput > 0f)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }

    }
    public bool GetIsGrounded()
    {
        return isGrounded;      
    }
    public bool GetIsDashing()
    {
        return isDashing;      
    }

    // allow enemy to damage player
    public void TakeDamage(float damage)
    {
        health -= damage;

        Debug.Log("[test test] Remaining HP: " + health); // test test
    }
    private void PauseGame()
    {
        Time.timeScale = 0f;
    }
}
