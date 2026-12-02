using UnityEngine;

// Handles enemy health, knockback, contact damage and death.
// PlayerAttack deals regular damage, and the level manager keeps track of kills.
public class EnemyControl : MonoBehaviour
{
    private Rigidbody2D rb;

    //START HEALTH VARIABLES//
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
    public float knockbackTimer = 1f; // Time enemy cannot move during knockback (starts at 1 second).
    public float KnockBackForce = 5f; // Force applied when hit by player.
    private bool isKnockedback;
    private float knockbackDirectionX; // Horizontal direction enemy is pushed when hit by player.
    private float knockbackDirectionY; // Vertical direction enemy is pushed when hit by player.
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
        foreach (Collider2D enemyCollider in GetComponentsInChildren<Collider2D>(true))
            enemyCollider.enabled = false;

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
            // Choose a direction away from the hitbox on each axis.
            knockbackDirectionX = transform.position.x > otherCollider.transform.position.x ? 1f : -1f;
            knockbackDirectionY = transform.position.y > otherCollider.transform.position.y ? 1f : -1f;
            PushBackEnemy(knockbackDirectionX, knockbackDirectionY);
            return;
        }

        // PlayerEnv is the collider used by the partner's stomp mechanic.
        // Also accept the original Player tag for existing player contact checks.
        bool isPlayerEnv = otherCollider.tag == "PlayerEnv";
        if (!isPlayerEnv && !otherCollider.CompareTag("Player")) return;

        // Find the controller even if the collider is on a child of the player.
        PlayerController player = otherCollider.GetComponentInParent<PlayerController>();
        if (player == null || player.IsDead) return;

        // Dashes and ground pounds eliminate the enemy in one hit.
        if (player.IsDashAttacking || player.IsGroundPounding)
        {
            Die();
            return;
        }

        // Preserve the partner's stomp: bounce the player when touching from above.
        // Use Die instead of Destroy so stomps count towards the level and play death effects.
        if (isPlayerEnv && transform.position.y < otherCollider.transform.position.y && !player.GetIsDashing())
        {
            player.PushBackPlayer(Mathf.Sign(player.transform.position.y - transform.position.y));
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

    // A dash can begin while the player is already touching the enemy.
    // Only check dash kills here so normal contact damage is not repeated every frame.
    private void OnTriggerStay2D(Collider2D otherCollider)
    {
        if (isDead) return;
        if (otherCollider.tag != "PlayerEnv" && !otherCollider.CompareTag("Player")) return;
        PlayerController player = otherCollider.GetComponentInParent<PlayerController>();
        if (player != null && !player.IsDead && player.IsDashAttacking) Die();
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
