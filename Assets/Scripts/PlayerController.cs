using UnityEngine;
using System.Collections.Generic;

// Controls player movement, combat, health, audio and animations.
// EnemyControl handles alien deaths.
// BreakableWall handles panel destruction.
// ComicPageLevelManager checks if the player is dead.

public class PlayerController : MonoBehaviour
{
    private Rigidbody2D rb;
    private Animator anim;

    private float health = 100f;

    // BASIC MOVEMENT VARIABLES
    public float moveSpeed = 7.5f;
    public float footstepInterval = 0.3f;

    private float moveInput;
    private float footstepTimer = 0f;

    // DASH VARIABLES
    public float dashSpeed;
    public float horizontalDashSpeed = 15f;
    public float verticalDashSpeed = 10f;
    public float dashDuration = 0.15f;
    public float dashCooldown = 0f;
    public KeyCode dashKey = KeyCode.LeftShift;

    public bool enableDoubleTapDash = false;
    public float doubleTapTime = 0.25f;
    public bool rechargeAirDashAfterCooldown = false;

    private float dashTimer;
    private float cooldownTimer;

    private float lastLeftPress = float.NegativeInfinity;
    private float lastRightPress = float.NegativeInfinity;
    private float lastUpPress = float.NegativeInfinity;

    private Vector2 dashDirection;
    private bool canDashHor = true;
    private bool canDashVert = true;
    private float normalGravity;

    // GROUND POUND VARIABLES
    public float groundPoundSpeed = 42f;
    public bool canGroundPound = true;
    public bool breakPanelsWithGroundPound = true;

    private bool isGroundPounding;

    // KNOCKBACK VARIABLES
    public float knockbackTimer = 0f;
    public float KnockBackForce = 5f;

    // WALL SLIDE VARIABLES
    public float wallSlideSpeed = 2f;
    public float wallJumpHorizontal = 8f;
    public float wallJumpLockTime = 0.13f;

    private float wallLockTimer;
    private int wallSide;

    // JUMP VARIABLES
    public float jumpForce = 10f;
    public float fallMultiplier = 2.8f;
    public float maxFallSpeed = 25f;

    private int thisJump = 2;

    // STATE VARIABLES
    private bool isGrounded;
    private bool isDashing;
    private bool isRunning;
    private bool isSliding;
    private bool isKnockedback;
    private bool isDead;

    private readonly HashSet<Collider2D> grounds = new HashSet<Collider2D>();
    private readonly HashSet<Collider2D> walls = new HashSet<Collider2D>();

    public float CurrentHealth => Mathf.Clamp(health, 0f, 100f);
    public bool IsDead => isDead;
    public bool IsDashing => isDashing;
    public bool IsGroundPounding => isGroundPounding;
    public bool IsDashAttacking => isDashing || isGroundPounding;

    public bool GetIsGrounded()
    {
        return isGrounded;
    }

    public bool GetIsDashing()
    {
        return isDashing;
    }


    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();

        normalGravity = rb.gravityScale;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
    }


    private void Update()
    {
        if (HandleHealthCheck())
        {
            return;
        }

        moveInput = Input.GetAxisRaw("Horizontal");

        if (knockbackTimer > 0f || IsDashAttacking)
        {
            return;
        }

        HandleInput();
    }


    private void FixedUpdate()
    {
        if (isDead)
        {
            return;
        }

        cooldownTimer = Mathf.Max(0f, cooldownTimer - Time.fixedDeltaTime);
        wallLockTimer = Mathf.Max(0f, wallLockTimer - Time.fixedDeltaTime);

        RefreshGroundAndWallState();

        if (HandleKnockbackCheck())
        {
            return;
        }

        if (HandleDashCheck())
        {
            return;
        }

        HandleMovement();
        HandleWallSlide();
        HandleRunAnimation();
    }


    private void HandleInput()
    {
        if (Input.GetKeyDown(dashKey) || Input.GetKeyDown(KeyCode.RightShift))
        {
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
            {
                StartDash(Vector2.down);
            }
            else if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
            {
                StartDash(Vector2.up);
            }
            else
            {
                StartDash(moveInput < 0f || (moveInput == 0f && transform.localScale.x < 0f) ? Vector2.left : Vector2.right);
            }
        }

        if (enableDoubleTapDash)
        {
            if (Input.GetKeyDown(KeyCode.A))
            {
                CheckDoubleTap(ref lastLeftPress, Vector2.left);
            }

            if (Input.GetKeyDown(KeyCode.D))
            {
                CheckDoubleTap(ref lastRightPress, Vector2.right);
            }

            if (Input.GetKeyDown(KeyCode.W))
            {
                CheckDoubleTap(ref lastUpPress, Vector2.up);
            }
        }
        else
        {
            lastLeftPress = float.NegativeInfinity;
            lastRightPress = float.NegativeInfinity;
            lastUpPress = float.NegativeInfinity;
        }

        if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
        {
            StartDash(Vector2.down);
        }

        if (IsDashAttacking)
        {
            return;
        }

        if (!Input.GetKeyDown(KeyCode.Space))
        {
            return;
        }

        if (!isGrounded && wallSide != 0 && wallLockTimer <= 0f)
        {
            rb.linearVelocity = new Vector2(-wallSide * wallJumpHorizontal, jumpForce);
            wallLockTimer = wallJumpLockTime;

            Face(-wallSide);
            thisJump = Mathf.Max(0, thisJump - 1);
        }
        else if (thisJump > 0)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            thisJump--;
        }
        else
        {
            return;
        }

        isGrounded = false;
        rb.gravityScale = normalGravity;

        if (PlayerAudioManager.instance != null)
        {
            PlayerAudioManager.instance.PlayJumpGruntSound();
        }
    }


    private void CheckDoubleTap(ref float lastPress, Vector2 direction)
    {
        if (Time.time - lastPress <= doubleTapTime)
        {
            StartDash(direction);
            lastPress = float.NegativeInfinity;
        }
        else
        {
            lastPress = Time.time;
        }
    }


    private void HandleMovement()
    {
        Vector2 playerVelocity = rb.linearVelocity;

        if (wallLockTimer <= 0f)
        {
            playerVelocity.x = moveInput * moveSpeed;

            if (moveInput != 0f)
            {
                Face(moveInput);
            }
        }

        playerVelocity.y = Mathf.Max(playerVelocity.y, -maxFallSpeed);
        rb.linearVelocity = playerVelocity;

        rb.gravityScale = playerVelocity.y < 0f ? normalGravity * fallMultiplier : normalGravity;
    }


    private void Face(float direction)
    {
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * Mathf.Sign(direction);
        transform.localScale = scale;
    }


    private void StartDash(Vector2 direction)
    {
        if (IsDashAttacking || cooldownTimer > 0f)
        {
            return;
        }

        if (direction.y < 0f && (!canGroundPound || isGrounded))
        {
            return;
        }

        if (direction.y > 0f && !canDashVert)
        {
            return;
        }

        if (direction.x != 0f && !canDashHor)
        {
            return;
        }

        dashDirection = direction;
        dashTimer = dashDuration;

        isGroundPounding = direction.y < 0f;
        isDashing = !isGroundPounding;

        dashSpeed = isGroundPounding ? groundPoundSpeed : direction.y > 0f ? verticalDashSpeed : horizontalDashSpeed;

        if (direction.y > 0f)
        {
            canDashVert = false;
        }

        if (direction.x != 0f)
        {
            if (!isGrounded)
            {
                canDashHor = false;
            }

            Face(direction.x);
        }

        rb.gravityScale = isGroundPounding ? 0f : normalGravity;
        rb.linearVelocity = direction * dashSpeed;

        SetAnimation("isDashingHor", direction.x != 0f);
        SetAnimation("isDashingVert", direction.y > 0f);
        SetAnimation("isRunning", false);
        SetAnimation("isSliding", false);

        if (PlayerAudioManager.instance != null)
        {
            PlayerAudioManager.instance.PlayDashGruntSound();
            PlayerAudioManager.instance.PlayDashSound();
        }
    }


    private bool HandleDashCheck()
    {
        if (!IsDashAttacking)
        {
            return false;
        }

        if (isGroundPounding || dashTimer > 0f)
        {
            dashTimer -= Time.fixedDeltaTime;
            rb.linearVelocity = dashDirection * dashSpeed;
            return true;
        }

        EndDash();
        return false;
    }


    private void EndDash()
    {
        if (!IsDashAttacking)
        {
            return;
        }

        isDashing = false;
        isGroundPounding = false;
        dashTimer = 0f;
        cooldownTimer = dashCooldown;

        rb.gravityScale = normalGravity;

        SetAnimation("isDashingHor", false);
        SetAnimation("isDashingVert", false);
    }


    private void RefreshGroundAndWallState()
    {
        grounds.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy);
        walls.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy);

        bool landed = grounds.Count > 0 && rb.linearVelocity.y <= 0.01f;
        bool justLanded = landed && !isGrounded;

        if (justLanded)
        {
            thisJump = 2;
        }

        if (!landed && isGrounded && thisJump == 2)
        {
            thisJump = 1;
        }

        isGrounded = landed;

        if (justLanded || (rechargeAirDashAfterCooldown && cooldownTimer <= 0f && !IsDashAttacking))
        {
            canDashHor = true;
            canDashVert = true;
        }

        wallSide = 0;

        foreach (Collider2D wall in walls)
        {
            int side = wall.bounds.center.x < transform.position.x ? -1 : 1;

            if (wallSide == 0 || moveInput * side > 0f)
            {
                wallSide = side;
            }
        }

        SetAnimation("isGrounded", isGrounded);
    }


    private void HandleWallSlide()
    {
        isSliding = !isGrounded && wallSide != 0 && moveInput * wallSide > 0f && rb.linearVelocity.y < 0f && wallLockTimer <= 0f;

        if (isSliding)
        {
            rb.linearVelocity = new Vector2(0f, Mathf.Max(rb.linearVelocity.y, -wallSlideSpeed));
        }

        SetAnimation("isSliding", isSliding);
    }


    private void HandleRunAnimation()
    {
        isRunning = isGrounded && Mathf.Abs(rb.linearVelocity.x) > 0.01f;
        SetAnimation("isRunning", isRunning);

        if (!isRunning)
        {
            footstepTimer = 0f;
            return;
        }

        footstepTimer -= Time.fixedDeltaTime;

        if (footstepTimer <= 0f)
        {
            if (PlayerAudioManager.instance != null)
            {
                PlayerAudioManager.instance.PlayRunSound();
            }

            footstepTimer = footstepInterval;
        }
    }


    private void OnTriggerEnter2D(Collider2D other)
    {
        if (TryKillAlien(other) || TryBreakPanel(other))
        {
            return;
        }

        if (other.CompareTag("Ground") || other.CompareTag("BreakableFloor"))
        {
            grounds.Add(other);
        }

        if (other.CompareTag("Wall") || other.CompareTag("BreakableWall"))
        {
            walls.Add(other);
        }

        if (other.CompareTag("Hazard"))
        {
            TakeDamage(20f);

            if (!isDead)
            {
                PushBackPlayer(transform.position.x > other.transform.position.x ? 1f : -1f, transform.position.y > other.transform.position.y ? 1f : -1f);
            }
        }
    }


    private void OnTriggerExit2D(Collider2D other)
    {
        grounds.Remove(other);
        walls.Remove(other);
    }


    private void OnTriggerStay2D(Collider2D other)
    {
        if (!TryKillAlien(other))
        {
            TryBreakPanel(other);
        }
    }


    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandleAttackCollision(collision);
    }


    private void OnCollisionStay2D(Collision2D collision)
    {
        HandleAttackCollision(collision);
    }


    private void HandleAttackCollision(Collision2D collision)
    {
        if (!IsDashAttacking || isDead || TryKillAlien(collision.collider))
        {
            return;
        }

        if (TryBreakPanel(collision.collider))
        {
            return;
        }

        if (!isGroundPounding)
        {
            return;
        }

        foreach (ContactPoint2D contact in collision.contacts)
        {
            if (Vector2.Dot(contact.normal, dashDirection) >= -0.5f)
            {
                continue;
            }

            EndDash();
            rb.linearVelocity = Vector2.zero;
            return;
        }
    }


    private bool TryBreakPanel(Collider2D otherCollider)
    {
        if (!IsDashAttacking || isDead)
        {
            return false;
        }

        BreakableWall breakablePanel = otherCollider.GetComponentInParent<BreakableWall>();

        if (breakablePanel == null)
        {
            return false;
        }

        if (isGroundPounding && !breakPanelsWithGroundPound)
        {
            return false;
        }

        bool isFloor = otherCollider.CompareTag("BreakableFloor") || breakablePanel.CompareTag("BreakableFloor");
        bool isWall = otherCollider.CompareTag("BreakableWall") || breakablePanel.CompareTag("BreakableWall");

        if (dashDirection.x != 0f && isFloor)
        {
            return false;
        }

        if (dashDirection.y != 0f && isWall && !isFloor)
        {
            return false;
        }

        Vector2 directionToPanel = (Vector2)otherCollider.bounds.center - rb.position;

        if (Vector2.Dot(directionToPanel, dashDirection) < 0f)
        {
            return false;
        }

        if (!breakablePanel.TryBreak(true))
        {
            return false;
        }

        rb.linearVelocity = dashDirection * dashSpeed;
        return true;
    }


    private bool TryKillAlien(Collider2D other)
    {
        if (!IsDashAttacking || isDead)
        {
            return false;
        }

        EnemyControl enemy = other.GetComponentInParent<EnemyControl>();

        if (enemy == null)
        {
            return false;
        }

        enemy.Die();
        rb.linearVelocity = dashDirection * dashSpeed;

        return true;
    }


    public void PushBackPlayer(float directionX, float directionY)
    {
        if (isDead)
        {
            return;
        }

        EndDash();

        if (PlayerAudioManager.instance != null)
        {
            PlayerAudioManager.instance.PlayHurtSound();
            PlayerAudioManager.instance.PlayPowSound();
        }

        rb.gravityScale = normalGravity;
        rb.linearVelocity = new Vector2(directionX * KnockBackForce, directionY * KnockBackForce);
        knockbackTimer = 0.5f;
    }


    public void PushBackPlayer(float directionY)
    {
        if (isDead)
        {
            return;
        }

        EndDash();
        rb.linearVelocity = new Vector2(0f, directionY * KnockBackForce);
    }


    private bool HandleKnockbackCheck()
    {
        isKnockedback = knockbackTimer > 0f;

        if (isKnockedback)
        {
            knockbackTimer -= Time.fixedDeltaTime;
        }

        SetAnimation("isKnockedback", isKnockedback);

        if (isKnockedback)
        {
            SetAnimation("isRunning", false);
            SetAnimation("isSliding", false);
        }

        return isKnockedback;
    }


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

            if (LevelAudioManager.instance != null && PlayerAudioManager.instance != null)
            {
                LevelAudioManager.instance.StopOtherAudio(PlayerAudioManager.instance.playerSoundEffectAudio);
                PlayerAudioManager.instance.PlayLoseSound();
            }
        }

        return isDead;
    }


    public void TakeDamage(float damage)
    {
        if (isDead)
        {
            return;
        }

        health -= damage;
        HandleHealthCheck();
    }


    private void SetAnimation(string parameter, bool value)
    {
        if (anim != null)
        {
            anim.SetBool(parameter, value);
        }
    }


    private void OnDisable()
    {
        if (rb != null)
        {
            rb.gravityScale = normalGravity;
        }
    }
}