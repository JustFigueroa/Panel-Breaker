using UnityEngine;

// Handles enemy health, knockback, contact damage, audio and death.
// EnemyAI handles patrol, chase and scatter behavior.
// PlayerController handles attacks and ground pounds.
public class EnemyControl : MonoBehaviour
{
    private Rigidbody2D rb;
    private EnemyAudio enemyAudio;

    // HEALTH VARIABLES
    private float health = 20f;
    private bool isDead;

    // CONTACT DAMAGE VARIABLES
    [Header("Contact Damage")]
    public float touchDamage = 20f;
    public bool enableContactDamage = false;

    // KNOCKBACK VARIABLES
    [Header("Knockback")]
    public float knockbackTimer = 1f;
    public float KnockBackForce = 5f;

    private bool isKnockedback;
    private float knockbackDirectionX;
    private float knockbackDirectionY;


    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        enemyAudio = GetComponent<EnemyAudio>();
    }


    private void Update()
    {
        if (HandleKnockbackCheck())
        {
            return;
        }
    }


    public bool IsKnockedBack()
    {
        return knockbackTimer > 0f;
    }


    public void TakeDamage()
    {
        if (isDead)
        {
            return;
        }

        if (enemyAudio != null)
        {
            enemyAudio.PlayHitSound();
        }

        health -= 5f;

        if (health <= 0f)
        {
            Die();
        }
    }


    public void Die()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;

        if (enemyAudio != null)
        {
            enemyAudio.PlayDeathSound();
        }

        if (ComicPageLevelManager.Instance != null)
        {
            ComicPageLevelManager.Instance.EnemyKilled();
        }

        foreach (Collider2D enemyCollider in GetComponentsInChildren<Collider2D>(true))
        {
            enemyCollider.enabled = false;
        }

        EnemyDeathEffect deathEffect = GetComponent<EnemyDeathEffect>();

        if (deathEffect != null)
        {
            deathEffect.PlayDeathEffectAndDestroy();
        }
        else
        {
            Destroy(gameObject);
        }
    }


    private void OnTriggerEnter2D(Collider2D otherCollider)
    {
        if (isDead)
        {
            return;
        }

        if (otherCollider.CompareTag("PlayerHitbox"))
        {
            knockbackDirectionX = transform.position.x > otherCollider.transform.position.x ? 1f : -1f;
            knockbackDirectionY = transform.position.y > otherCollider.transform.position.y ? 1f : -1f;

            PushBackEnemy(knockbackDirectionX, knockbackDirectionY);

            if (enemyAudio != null)
            {
                enemyAudio.PlayKnockbackSound();
            }

            return;
        }

        bool isPlayerEnv = otherCollider.CompareTag("PlayerEnv");
        bool isPlayer = otherCollider.CompareTag("Player");

        if (!isPlayerEnv && !isPlayer)
        {
            return;
        }

        PlayerController player = otherCollider.GetComponentInParent<PlayerController>();

        if (player == null || player.IsDead)
        {
            return;
        }

        if (player.IsDashAttacking || player.IsGroundPounding)
        {
            Die();
            return;
        }

        if (isPlayerEnv && transform.position.y < otherCollider.transform.position.y && !player.GetIsDashing())
        {
            player.PushBackPlayer(Mathf.Sign(player.transform.position.y - transform.position.y));
            Die();
            return;
        }

        if (!enableContactDamage || player.knockbackTimer > 0f)
        {
            return;
        }

        float playerKnockbackDirectionX = player.transform.position.x > transform.position.x ? 1f : -1f;
        float playerKnockbackDirectionY = player.transform.position.y > transform.position.y ? 1f : -1f;

        player.TakeDamage(touchDamage);

        if (!player.IsDead)
        {
            player.PushBackPlayer(playerKnockbackDirectionX, playerKnockbackDirectionY);
        }
    }


    private void OnTriggerStay2D(Collider2D otherCollider)
    {
        if (isDead)
        {
            return;
        }

        if (!otherCollider.CompareTag("PlayerEnv") && !otherCollider.CompareTag("Player"))
        {
            return;
        }

        PlayerController player = otherCollider.GetComponentInParent<PlayerController>();

        if (player != null && !player.IsDead && player.IsDashAttacking)
        {
            Die();
        }
    }


    private bool HandleKnockbackCheck()
    {
        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.deltaTime;
            isKnockedback = true;
        }
        else
        {
            isKnockedback = false;
        }

        return isKnockedback;
    }


    private void PushBackEnemy(float directionX, float directionY)
    {
        if (rb == null)
        {
            return;
        }

        rb.linearVelocity = new Vector2(directionX * KnockBackForce, directionY * KnockBackForce);
        knockbackTimer = 0.5f;
    }
}