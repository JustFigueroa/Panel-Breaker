using UnityEngine;

// Handles enemy health, knockback, contact damage and death.
// PlayerAttack deals regular damage, and the level manager keeps track of kills.
public class EnemyControl : MonoBehaviour
{
    //START HEALTH VARIABLES//
    private Rigidbody2D rb;
    private float health = 20f; // Enemy health; four regular hits will defeat it.
    private bool isDead;

    //END HEALTH VARIABLES//

    //START CONTACT DAMAGE VARIABLES//
    [Header("Contact Damage")]
    public float touchDamage = 20f; // Health lost by the player when touching this enemy.
    public bool enableContactDamage = false; // Turn on if touching enemies should hurt the player.

    //END CONTACT DAMAGE VARIABLES//

    //START KNOCKBACK VARIABLES//
    [Header("Knockback")]
    public float knockbackTimer = 1f; //Time enemy is knocked back and cant move after being hit by player (starts at 1 second).
    public float KnockBackForce = 5f; //Force applied when hit by player
    private bool isKnockedback;
    private float knockbackDirectionX; // Direction enemy is pushed when hit by player X
    private float knockbackDirectionY; // Direction enemy is pushed when hit by player Y

    //END KNOCKBACKVARIABLES//

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    // Get the enemy Rigidbody so we can push it back when hit.
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    // Update is called once per frame
    // Update the knockback timer each frame.
    void Update()
    {
        if (HandleKnockbackCheck()) return;
    }

    // need to know if the enemy is currently experiencing knockback
    // Enemy AI can use this to avoid moving during knockback.
    public bool IsKnockedBack()
    {
        return knockbackTimer > 0f;
    }

    // A regular attack removes 5 health. Dashes kill the enemy immediately.
    public void TakeDamage()
    {
        if (isDead) return;
        health -= 5f;
        if (health <= 0f)
            Die();
    }

    // Remove the enemy and report the kill only once.
    public void Die()
    {
        if (isDead) return;
        // Prevent duplicate kills from multiple colliders.
        isDead = true;

        // Tell the level manager that one alien was eliminated.
        ComicPageLevelManager.Instance?.EnemyKilled();

        // Disable collisions and play the existing death particles.
        // Stop the enemy from hitting anything while it is being removed.
        foreach (Collider2D enemyCollider in GetComponentsInChildren<Collider2D>(true)) enemyCollider.enabled = false;
        // If no death effect is attached, just remove the enemy.
        EnemyDeathEffect deathEffect = GetComponent<EnemyDeathEffect>();
        if (deathEffect != null)
            deathEffect.PlayDeathEffectAndDestroy();
        else
            Destroy(gameObject);
    }

    // Check what the enemy touches and respond to attacks or player contact.
    void OnTriggerEnter2D(Collider2D otherCollider)
    {
        if (isDead) return;

        // Push the enemy away from the player's attack hitbox.
        // PlayerAttack handles the actual damage from a regular attack.
        if (otherCollider.CompareTag("PlayerHitbox"))
        {
<<<<<<< Updated upstream
            if (transform.position.x > other.transform.position.x)
                KnockbackDirectionX = 1f;
            else
                KnockbackDirectionX = -1f;
            if (transform.position.y > other.transform.position.y)
                KnockbackDirectionY = 1f;
            else
                KnockbackDirectionY = -1f;
            PushBackEnemy(KnockbackDirectionX, KnockbackDirectionY);
        }
        if (other.CompareTag("PlayerEnv"))
        {
            PlayerController player = other.GetComponent<PlayerController>();
            if (transform.position.y < other.transform.position.y && !player.GetIsDashing())
            {
                player.PushBackPlayer(Mathf.Sign(player.transform.position.y - transform.position.y));
                Destroy(gameObject);
            }
=======
            // Choose a direction away from the hitbox on each axis.
            knockbackDirectionX = transform.position.x > otherCollider.transform.position.x ? 1f : -1f;
            knockbackDirectionY = transform.position.y > otherCollider.transform.position.y ? 1f : -1f;
            PushBackEnemy(knockbackDirectionX, knockbackDirectionY);
            return;
>>>>>>> Stashed changes
        }

        // Ignore objects that are not the player.
        if (!otherCollider.CompareTag("Player")) return;

        PlayerController player = otherCollider.GetComponentInParent<PlayerController>();
        if (player == null || player.IsDead) return;

        // Dashes and ground pounds eliminate the enemy in one hit.
        if (player.IsDashAttacking || player.IsGroundPounding)
        {
            Die();
            return;
        }

        // Only hurt the player on contact if enabled and they are not in knockback.
        if (!enableContactDamage || player.knockbackTimer > 0f) return;

        // Find which direction to push the player away from the enemy.
        float playerKnockbackDirectionX = player.transform.position.x > transform.position.x ? 1f : -1f;
        float playerKnockbackDirectionY = player.transform.position.y > transform.position.y ? 1f : -1f;
        player.TakeDamage(touchDamage);
        if (!player.IsDead) player.PushBackPlayer(playerKnockbackDirectionX, playerKnockbackDirectionY);
    }

    // Count down the time the enemy spends in knockback.
    private bool HandleKnockbackCheck()
    {
        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.deltaTime;
            isKnockedback = true;
        }
        else isKnockedback = false;
        return isKnockedback;
    }

    // Apply knockback velocity and keep the enemy in knockback for half a second.
    private void PushBackEnemy(float directionX, float directionY)
    {
        if (rb == null) return;
        rb.linearVelocity = new Vector2(directionX * KnockBackForce, directionY * KnockBackForce);
        knockbackTimer = 0.5f;
    }
}
