using UnityEngine;
using System.Collections.Generic;

// Controls player movement, combat, health, audio and animations.
// EnemyControl handles alien deaths; BreakableWall handles panel destruction.
// GameHUD reads player health, and ComicPageLevelManager checks if the player is dead.
public class PlayerController : MonoBehaviour
{
    private Rigidbody2D rb;
    private Animator anim;
    private float health = 100f; //Player health, when 0 player dies game over or something

    //BASIC MOVEMENT VARIABLES//
    [Header("Movement")]
    private float moveInput;
    public float moveSpeed = 7.5f; //Speed the player moves left and right
    public float footstepInterval = 0.3f; // Interval between footstep sounds
    private float footstepTimer = 0f; // Timer for footstep sounds
    //END BASIC MOVEMENT VARIABLES//

    //START DASH VARIABLES//
    [Header("Dash")]
    public float dashSpeed; //Speed player dashes in. Varies for horizontal / Vertical
    public float horizontalDashSpeed = 15f;
    public float verticalDashSpeed = 10f;
    public float dashDuration = 0.15f; //Duration of the dash in seconds
    public float dashCooldown = 0f;
    public KeyCode dashKey = KeyCode.LeftShift;
    // Unchecked by default: Shift still works even when double-tap is disabled.
    public bool enableDoubleTapDash = false;
    public float doubleTapTime = 0.25f; //Time window for double tap input to trigger dash
    // False means used air dashes recharge on landing instead of after a cooldown.
    public bool rechargeAirDashAfterCooldown = false;
    private float dashTimer; //Timer for dash duration
    private float cooldownTimer;
    private float lastLeftPress = float.NegativeInfinity;
    private float lastRightPress = float.NegativeInfinity;
    private float lastUpPress = float.NegativeInfinity;
    private Vector2 dashDirection; //Direction player dashes in
    private bool canDashHor = true, canDashVert = true;
    private float normalGravity;
    public float doubleTapTime = .25f; //Time window for double tap input to trigger dash
    private float dashTimer; //Timer for dash duration. when > 0 player is dashing and cant move
    private float lastLeftPress = -1f; //Time of last left key press
    private float lastRightPress = -1f; //Time of last right key press
    private float lastUpPress = -1f; //Time of last up key press
    private float lastDownPress = -1f; //Time of last down key press
    private Vector2 dashDirection; //Direction player dashes in, set by double tap input
    //END DASH VARIABLES//

    [Header("Ground Pound")]
    public float groundPoundSpeed = 42f;
    public bool canGroundPound = true;
    public bool breakPanelsWithGroundPound = true;
    private bool isGroundPounding;

    //START KNOCKBACK VARIABLES//
    [Header("Knockback")]
    public float knockbackTimer = 0f; //Time player is knocked back and cant move after being hit by hazard / enemy
    public float KnockBackForce = 5f; //Force applied when hit by hazard / enemy
    //END KNOCKBACKVARIABLES//

    //START WALLSLIDE VARIABLES//
    [Header("Wall Slide")]
    public float wallSlideSpeed = 2f;
    public float wallJumpHorizontal = 8f;
    public float wallJumpLockTime = 0.13f;
    private float wallLockTimer;
    // -1 = wall on left, 0 = no wall, 1 = wall on right.
    private int wallSide;
    //END WALLSLIDE VARIABLES//

    //START JUMP VARIABLES//
    [Header("Jump")]
    public float jumpForce = 10f; //Force applied when player jumps
    public float fallMultiplier = 2.8f; //Fall faster so jumping feels less floaty
    public float maxFallSpeed = 25f;
    private int thisJump = 2; //Number of possible player jumps. used for double jump feature
    //END JUMP VARIABLES//

    //Bools used for verification checks and animation purposes;
    private bool isGrounded, isDashing, isRunning, isSliding, isKnockedback, isDead;
    // Track overlapping sensors so leaving one tile does not cancel another contact.
    private readonly HashSet<Collider2D> grounds = new HashSet<Collider2D>();
    private readonly HashSet<Collider2D> walls = new HashSet<Collider2D>();
    private bool isGrounded, isDashing, isRunning, isSliding, isKnockedback, isDead, canGroundSmash;  
    private bool canDashHor, canDashVert, wallOnLeft, wallOnRight;

    // Keep these available for the HUD, enemies and level manager.
    // GameHUD reads this value; other scripts deal damage through TakeDamage.
    public float CurrentHealth => Mathf.Clamp(health, 0f, 100f);
    public bool IsDead => isDead;
    public bool IsDashing => isDashing;
    public bool IsGroundPounding => isGroundPounding;
    // Both regular dashes and ground pounds count as attacks.
    public bool IsDashAttacking => isDashing || isGroundPounding;
    // Keep the original method names so older partner scripts still work.
    public bool GetIsGrounded() => isGrounded;
    public bool GetIsDashing() => isDashing;

    // Get components on this player and remember its original gravity.
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        normalGravity = rb.gravityScale;
        // Check for collisions along the player's movement to reduce tunneling at dash speeds.
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
    }

    // Update is called once per frame
    private void Update()
    {
        if (HandleHealthCheck()) return;
        moveInput = Input.GetAxisRaw("Horizontal");
        if (knockbackTimer > 0f || IsDashAttacking) return;
        HandleInput();
    }

    // FixedUpdate handles physics at a consistent rate.
    private void FixedUpdate()
    {
        if (isDead) return;
        cooldownTimer = Mathf.Max(0f, cooldownTimer - Time.fixedDeltaTime);
        wallLockTimer = Mathf.Max(0f, wallLockTimer - Time.fixedDeltaTime);
        RefreshGroundAndWallState();
        if (HandleKnockbackCheck()) return;
        if (HandleDashCheck()) return;
        HandleMovement();
        HandleWallSlide();
        HandleRunAnimation();
    }

    // Read key presses once per frame. Physics movement is handled in FixedUpdate.
    private void HandleInput()
    {
        //Dash Logic: Shift uses the held direction or the direction player faces.
        if (Input.GetKeyDown(dashKey) || Input.GetKeyDown(KeyCode.RightShift))
        {
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) StartDash(Vector2.down);
            else if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) StartDash(Vector2.up);
            else StartDash(moveInput < 0 || (moveInput == 0 && transform.localScale.x < 0) ? Vector2.left : Vector2.right);
        }
        if (enableDoubleTapDash)
        {
            if (Input.GetKeyDown(KeyCode.A)) CheckDoubleTap(ref lastLeftPress, Vector2.left);
            if (Input.GetKeyDown(KeyCode.D)) CheckDoubleTap(ref lastRightPress, Vector2.right);
            if (Input.GetKeyDown(KeyCode.W)) CheckDoubleTap(ref lastUpPress, Vector2.up);
        }
        // Clear old taps when the optional input is turned off.
        else lastLeftPress = lastRightPress = lastUpPress = float.NegativeInfinity;

        if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) StartDash(Vector2.down);
        if (IsDashAttacking) return;

        //Jump Logic
        if (!Input.GetKeyDown(KeyCode.Space)) return;
        // Wall jump takes priority over a normal or double jump.
        if (!isGrounded && wallSide != 0 && wallLockTimer <= 0f)
        {
            rb.linearVelocity = new Vector2(-wallSide * wallJumpHorizontal, jumpForce);
            wallLockTimer = wallJumpLockTime;
            Face(-wallSide);
            thisJump = Mathf.Max(0, thisJump - 1);
        }
        //Double Jump Feature, maybe pickup item can increase this value
        else if (thisJump > 0)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            thisJump--;
        }
        else return;
        isGrounded = false;
        rb.gravityScale = normalGravity;
        if (PlayerAudioManager.instance != null)
            PlayerAudioManager.instance.PlaySound(PlayerAudioManager.instance.jumpGruntSound);
    }

    // Compare the current press with the previous press of the same key.
    private void CheckDoubleTap(ref float lastPress, Vector2 direction)
    {
        if (Time.time - lastPress <= doubleTapTime)
        {
            StartDash(direction);
            lastPress = float.NegativeInfinity;
        }
        else lastPress = Time.time;
    }

    // Apply horizontal speed directly and increase gravity while falling.
    private void HandleMovement()
    {
        //Horizontal Movement
        // Current player speed and direction: x is horizontal, y is vertical.
        Vector2 playerVelocity = rb.linearVelocity;
        if (wallLockTimer <= 0f)
        {
            playerVelocity.x = moveInput * moveSpeed;
            if (moveInput != 0f) Face(moveInput);
        }
        playerVelocity.y = Mathf.Max(playerVelocity.y, -maxFallSpeed);
        rb.linearVelocity = playerVelocity;
        rb.gravityScale = playerVelocity.y < 0f ? normalGravity * fallMultiplier : normalGravity;
    }

    // Flip the player sprite by changing the sign of its X scale.
    private void Face(float direction)
    {
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * Mathf.Sign(direction);
        transform.localScale = scale;
    }

    // Check if the requested dash is allowed, then set its speed and direction.
    private void StartDash(Vector2 direction)
    {
        if (IsDashAttacking || cooldownTimer > 0f) return;
        if (direction.y < 0 && (!canGroundPound || isGrounded)) return;
        if (direction.y > 0 && !canDashVert) return;
        if (direction.x != 0 && !canDashHor) return;
        dashDirection = direction;
        dashTimer = dashDuration;
        isGroundPounding = direction.y < 0;
        isDashing = !isGroundPounding;
        dashSpeed = isGroundPounding ? groundPoundSpeed : direction.y > 0 ? verticalDashSpeed : horizontalDashSpeed;
        if (direction.y > 0) canDashVert = false;
        if (direction.x != 0)
        {
            if (!isGrounded) canDashHor = false;
            Face(direction.x);
        }
        // Keep gravity during normal dashes, like the original controller.
        rb.gravityScale = isGroundPounding ? 0f : normalGravity;
        rb.linearVelocity = direction * dashSpeed;
        SetAnimation("isDashingHor", direction.x != 0);
        SetAnimation("isDashingVert", direction.y > 0);
        SetAnimation("isRunning", false);
        SetAnimation("isSliding", false);
        if (PlayerAudioManager.instance != null)
            PlayerAudioManager.instance.PlaySound(PlayerAudioManager.instance.dashGruntSound);
        //PlayerAudioManager.instance.PlaySound(PlayerAudioManager.instance.dashSound);
    }

    // Return true while attacking so normal movement cannot interrupt the dash.
    // A ground pound continues until a solid surface stops it.
    private bool HandleDashCheck()
    {
        if (!IsDashAttacking) return false;
        if (isGroundPounding || dashTimer > 0f)
        {
            dashTimer -= Time.fixedDeltaTime;
            rb.linearVelocity = dashDirection * dashSpeed;
            return true;
        }
        // Keep vertical momentum when the dash ends, like the original controller.
        EndDash();
        return false;
    }

    // Clear the attack state, restore gravity and start the cooldown.
    private void EndDash()
    {
        if (!IsDashAttacking) return;
        isDashing = isGroundPounding = false;
        dashTimer = 0f;
        cooldownTimer = dashCooldown;
        rb.gravityScale = normalGravity;
        SetAnimation("isDashingHor", false);
        SetAnimation("isDashingVert", false);
    }

    // Remove destroyed panels, check if the player is grounded, and identify nearby walls.
    private void RefreshGroundAndWallState()
    {
        //Ground check used for jump feature and animation purposes also resets jump counter
        grounds.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy);
        walls.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy);
        bool landed = grounds.Count > 0 && rb.linearVelocity.y <= 0.01f;
        // Landing restores jumps and dash availability.
        bool justLanded = landed && !isGrounded;
        if (justLanded) thisJump = 2;
        if (!landed && isGrounded && thisJump == 2) thisJump = 1;
        isGrounded = landed;
        if (justLanded || (rechargeAirDashAfterCooldown && cooldownTimer <= 0f && !IsDashAttacking))
            canDashHor = canDashVert = true;
        wallSide = 0;
        foreach (Collider2D wall in walls)
        {
            int side = wall.bounds.center.x < transform.position.x ? -1 : 1;
            if (wallSide == 0 || moveInput * side > 0f) wallSide = side;
        }
        SetAnimation("isGrounded", isGrounded);
    }

    // Slow falling when the player presses toward a wall while airborne.
    private void HandleWallSlide()
    {
        isSliding = !isGrounded && wallSide != 0 && moveInput * wallSide > 0 && rb.linearVelocity.y < 0 && wallLockTimer <= 0;
        if (isSliding)
            rb.linearVelocity = new Vector2(0f, Mathf.Max(rb.linearVelocity.y, -wallSlideSpeed));
        SetAnimation("isSliding", isSliding);
    }

    // Update running animation and play footsteps at regular intervals.
    private void HandleRunAnimation()
    {
        //Run logic for sound and anim
        isRunning = isGrounded && Mathf.Abs(rb.linearVelocity.x) > 0.01f;
        SetAnimation("isRunning", isRunning);
        if (!isRunning) { footstepTimer = 0f; return; }
        footstepTimer -= Time.fixedDeltaTime;
        if (footstepTimer <= 0f)
        {
            if (PlayerAudioManager.instance != null)
                PlayerAudioManager.instance.PlaySound(PlayerAudioManager.instance.runSound);
            footstepTimer = footstepInterval;
        }
    }

    // Trigger sensors detect ground, walls, enemies and hazards.
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (TryKillAlien(other) || TryBreakPanel(other)) return;
        if (other.CompareTag("Ground") || other.CompareTag("BreakableFloor")) grounds.Add(other);
        if (other.CompareTag("Wall") || other.CompareTag("BreakableWall")) walls.Add(other);
        //hazard check used for knockback and health reduction
        if (other.CompareTag("Hazard"))
        {
            TakeDamage(20f);
            if (!isDead) PushBackPlayer(transform.position.x > other.transform.position.x ? 1f : -1f,
                                       transform.position.y > other.transform.position.y ? 1f : -1f);
        }
        if (other.gameObject.CompareTag("BreakableFloor")){
            if (canGroundSmash)
            {
                Destroy(other.gameObject);
            }
        }
        else if (other.gameObject.CompareTag("BreakableWall")){
            if (isDashing){
                Destroy(other.gameObject);
            }
        }
    }

    // Remove only the collider we stopped touching, not all contacts.
    private void OnTriggerExit2D(Collider2D other)
    {
        grounds.Remove(other);
        walls.Remove(other);
    }

    // Stay callbacks also detect attacks that begin while already touching an object.
    private void OnTriggerStay2D(Collider2D other)
    {
        if (!TryKillAlien(other)) TryBreakPanel(other);
    }
    private void OnCollisionEnter2D(Collision2D collision) => HandleAttackCollision(collision);
    private void OnCollisionStay2D(Collision2D collision) => HandleAttackCollision(collision);

    // Solid collisions can kill aliens or break panels during a dash or ground pound.
    private void HandleAttackCollision(Collision2D collision)
    {
        if (!IsDashAttacking || isDead || TryKillAlien(collision.collider)) return;
        // Breakable panels should not depend on the angle of a collision at a corner.
        if (TryBreakPanel(collision.collider)) return;

        // Stop a ground pound when it hits a solid surface underneath the player.
        if (!isGroundPounding) return;
        foreach (ContactPoint2D contact in collision.contacts)
        {
            if (Vector2.Dot(contact.normal, dashDirection) >= -0.5f) continue;
            EndDash();
            rb.linearVelocity = Vector2.zero;
            return;
        }
    }

    // Both trigger sensors and solid collisions can detect a breakable panel.
    private bool TryBreakPanel(Collider2D otherCollider)
    {
        if (!IsDashAttacking || isDead) return false;
        BreakableWall breakablePanel = otherCollider.GetComponentInParent<BreakableWall>();
        if (breakablePanel == null) return false;
        if (isGroundPounding && !breakPanelsWithGroundPound) return false;

        // A horizontal dash breaks walls, not the floor we are standing on.
        // Vertical attacks break floors or ceilings, not nearby side walls.
        bool isFloor = otherCollider.CompareTag("BreakableFloor") || breakablePanel.CompareTag("BreakableFloor");
        bool isWall = otherCollider.CompareTag("BreakableWall") || breakablePanel.CompareTag("BreakableWall");
        if (dashDirection.x != 0f && isFloor) return false;
        if (dashDirection.y != 0f && isWall && !isFloor) return false;

        // Ignore panels behind the player, even if a sensor is still touching them.
        Vector2 directionToPanel = (Vector2)otherCollider.bounds.center - rb.position;
        if (Vector2.Dot(directionToPanel, dashDirection) < 0f) return false;
        if (!breakablePanel.TryBreak(true)) return false;

        // Keep moving after the panel disappears.
        rb.linearVelocity = dashDirection * dashSpeed;
        return true;
    }

    // EnemyControl.Die handles the alien death and its level-count notification.
    // Restore dash velocity so the player can continue through the alien.
    private bool TryKillAlien(Collider2D other)
    {
        if (!IsDashAttacking || isDead) return false;
        EnemyControl enemy = other.GetComponentInParent<EnemyControl>();
        if (enemy == null) return false;
        enemy.Die();
        rb.linearVelocity = dashDirection * dashSpeed;
        return true;
    }

    // Called by hazards/enemies to interrupt attacks and push the player away.
    public void PushBackPlayer(float directionX, float directionY)
    {
        if (isDead) return;
        EndDash();
        if (PlayerAudioManager.instance != null)
        {
            PlayerAudioManager.instance.PlaySound(PlayerAudioManager.instance.hurtSound);
            PlayerAudioManager.instance.PlaySound(PlayerAudioManager.instance.powSound);
        }
        rb.gravityScale = normalGravity;
        rb.linearVelocity = new Vector2(directionX * KnockBackForce, directionY * KnockBackForce);
        knockbackTimer = 0.5f;
    }

    //overload for pushback player. Used whne stomping enemy
    public void PushBackPlayer(float directionY)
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
            PlayerAudioManager.instance.PlaySound(PlayerAudioManager.instance.jumpGruntSound);
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            thisJump--;
            
        }

        //Double Jump Feature, maybe pickup item can increase this value 
        else if (Input.GetKeyDown(KeyCode.Space) && !isGrounded && thisJump > 0)
        {
            PlayerAudioManager.instance.PlaySound(PlayerAudioManager.instance.jumpGruntSound);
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
                PlayerAudioManager.instance.PlaySound(PlayerAudioManager.instance.runSound);
                footstepTimer = footstepInterval;
            }
        }
        else footstepTimer = 0f;


    }

    // Temporarily block movement while knockback is active.
    private bool HandleKnockbackCheck()
    {
        isKnockedback = knockbackTimer > 0f;
        if (isKnockedback) knockbackTimer -= Time.fixedDeltaTime;
        SetAnimation("isKnockedback", isKnockedback);
        if (isKnockedback)
        {
            SetAnimation("isRunning", false);
            SetAnimation("isSliding", false);
        }
        return isKnockedback;
    }

    // Stop the player on death without destroying the component.
    // The level manager can still read IsDead to handle game over.
    private bool HandleHealthCheck()
    {
        if (health <= 0f && !isDead)
        {
            isDead = true;
            EndDash();
            rb.gravityScale = normalGravity;
            rb.linearVelocity = Vector2.zero;
            SetAnimation("isRunning", false);
            SetAnimation("isSliding", false);
            SetAnimation("isDead", true);
            // Keep this component so the level manager can detect death.
        }
        return isDead;
    }

    // allow enemy to damage player
    public void TakeDamage(float damage)
    {
        if (isDead) return;
        health -= damage;
        HandleHealthCheck();
    }

    // Avoid errors if an Animator is not attached.
    private void SetAnimation(string parameter, bool value)
    {
        if (anim != null) anim.SetBool(parameter, value);
    }

    // Restore normal gravity if the player component is disabled during an attack.
    private void OnDisable()
    {
        if (rb != null) rb.gravityScale = normalGravity;
    }
}
