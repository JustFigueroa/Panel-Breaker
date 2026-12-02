using Unity.VisualScripting;
using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    private Rigidbody2D rb;
    private EnemyControl enemyControl;
    private SpriteRenderer spriteRenderer;
    private Transform player;
    private EnemyAudio enemyAudio;


    // patrol variables
    public float patrolSpeed = 2f;
    public float patrolDistance = 10f;

    // detection variables
    public float wallCheckDistance = 0.8f;
    public float detectionRange = 5f;
    public float chaseSpeed = 3.5f;
    public float attackRange = 1f;

    // attack variables
    public float attackDamage = 10f;
    public float attackCooldown = 1.5f;
    private float attackTimer = 0f;

    private float startingX;
    private int direction = 1;
    public float scatterSpeed = 1f;
    private bool isScattering = false;
    public float scatterHeight = 0f;
    public float maxScatterHeight = 0f;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        enemyControl = GetComponent<EnemyControl>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        enemyAudio = GetComponent<EnemyAudio>();

        startingX = transform.position.x;

        // find the player in the scene (detection)
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
        {
            player = playerObject.transform;
        }
    }

    void FixedUpdate()
    {

        if (attackTimer > 0f)
        {
            attackTimer -= Time.fixedDeltaTime;
        }

        // don't interrupt knockback
        if (enemyControl.IsKnockedBack())
        {
            return;
        }

        if (player != null)
        {
            float distanceToPlayer = Vector2.Distance(
                transform.position, player.position
            );

            // stop moving when close enough to attack
            if (distanceToPlayer <= attackRange)
            {
                StopMoving();
                AttackPlayer();
                return;
            }

            // chase the player if they are close enough (dun dun)
            if (distanceToPlayer <= detectionRange)
            {
                ChasePlayer();
                return;
            }
        }

        // otherwiseeeee, continue patrolling!
        Patrol();
    }

    void Update()
    {
        if (player.transform.position.y > transform.position.y + scatterHeight && player.transform.position.y < transform.position.y + maxScatterHeight)
            {
                scatter();
            }

        else isScattering = false;
    }
    void Patrol()
    {
        enemyAudio.TryPlayPatrolSound();
        // check patrol boundaries
        if (transform.position.x >= startingX + patrolDistance)
        {
            direction = -1;
        }
        else if (transform.position.x <= startingX - patrolDistance)
        {
            direction = 1;
        }

        // turn around when encountering a wall
        if (IsWallAhead())
        {
            direction = -direction;
        }

        if (IsWallAhead())
        {
            StopMoving();
            return;
        }

        Move(patrolSpeed);
    }

    bool IsWallAhead()
    {
        Vector2 checkPosition = transform.position;
        Vector2 checkDirection = new Vector2(direction, 0f);

        RaycastHit2D[] hits = Physics2D.RaycastAll(
            checkPosition,
            checkDirection,
            wallCheckDistance
        );

        Debug.DrawRay(
            checkPosition,
            checkDirection * wallCheckDistance,
            Color.blue
        );

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider.CompareTag("Wall") &&
                !hit.collider.isTrigger)
            {
                return true;
            }
        }

        return false;
    }

    void ChasePlayer()
    {
        enemyAudio.TryPlayChaseSound();
        if (!isScattering)
        {
                
            // determine which side the player is on
            if (player.position.x > transform.position.x)
            {
                direction = 1;
            }
            else
            {
                direction = -1;
            }

            // stop if wall blocks the enemy
            if (IsWallAhead())
            {
                StopMoving();
                return;
            }

            Move(chaseSpeed);
        }
        else if (isScattering) return;
    }

    void AttackPlayer()
    {
        // wait until attack cooldown is done
        if (attackTimer > 0f)
        {
            return;
        }

        PlayerController playerController = player.GetComponent<PlayerController>();

        // damage the player
        if (playerController != null && playerController.enabled)
        {
            playerController.TakeDamage(attackDamage);
            playerController.PushBackPlayer(playerController.transform.position.x -transform.position.x, playerController.transform.position.y - transform.position.y);
            StartCoroutine(AttackFlash()); // DELETE THIS AFTER ANIMATION
            enemyAudio.PlayAttackSound();

            attackTimer = attackCooldown;

            Debug.Log("[test test] Player took " + attackDamage + " damage!"); //atest test
        }
    }

    // TESTING ENEMY ATTACK VISUALS. TAKE OUT WHEN ANIMATION READY
    System.Collections.IEnumerator AttackFlash()
    {
         Debug.Log("[test test] FLASH STARTED");

         Color originalColor = spriteRenderer.color;
        spriteRenderer.color = Color.cyan;

        yield return new WaitForSeconds(0.2f);

         spriteRenderer.color = originalColor;
    }

    void Move(float speed)
    {
        rb.linearVelocity = new Vector2(
            direction * speed,
            rb.linearVelocity.y
        );

        spriteRenderer.flipX = direction == -1;
    }

    void StopMoving()
    {
        rb.linearVelocity = new Vector2(
            0f,
            rb.linearVelocity.y
        );
    }
    void scatter()
    {
    enemyAudio.PlayScatterSound();
    isScattering = true;
    float directionX = transform.position.x - player.position.x;

    if (Mathf.Abs(directionX) < 0.1f)
    {
        directionX = Random.value > 0.5f ? 1f : -1f;
    }

    directionX = Mathf.Sign(directionX);

        rb.linearVelocity = new Vector2(directionX * scatterSpeed, rb.linearVelocity.y);
    
    }

}