using UnityEngine;
using System.Collections.Generic;

// Handles regular attacks on the ground and in the air.
// Dash attacks are handled separately in PlayerController.
public class PlayerAttack : MonoBehaviour
{
    //START ATTACK VARIABLES//
    public GameObject meleeAttackHitbox; // Turns on when the player attacks
    public float attackDuration = 0.25f; // Duration of a ground attack in seconds
    public float arielAttackDuration = 0.25f; // Duration of an aerial attack in seconds
    // Remember a mouse click briefly so the next attack can start after the current one.
    public float attackBufferTime = 0.12f;
    //END ATTACK VARIABLES//

    // Get movement and animation information from the player.
    private PlayerController playerController;
    private Animator playerAnim;
    // attackTimer = time left in the attack; bufferTimer = time left to use a click.
    private float attackTimer, bufferTimer;
    // Check whether the player is attacking on the ground or in the air.
    private bool isAttacking, isArielAttacking;
    // Name of the air attack setting in the Animator.
    private string aerialParameter;
    // Remember which enemies we hit so we do not damage them twice in one attack.
    private readonly HashSet<EnemyControl> hitEnemies = new HashSet<EnemyControl>();

    // Find the player scripts and turn off the attack hitbox at the start.
    private void Start()
    {
        playerController = GetComponentInParent<PlayerController>();
        playerAnim = GetComponentInParent<Animator>();
        // Both spellings of aerial are supported so older animations still work.
        foreach (AnimatorControllerParameter parameter in playerAnim.parameters)
        {
            if (parameter.type != AnimatorControllerParameterType.Bool) continue;
            if (parameter.name == "isAerialAttacking") { aerialParameter = parameter.name; break; }
            if (parameter.name == "isArielAttacking") aerialParameter = parameter.name;
        }
        if (aerialParameter == null) Debug.LogWarning("Missing aerial attack Animator bool.", this);
        // Make sure the player starts without attacking.
        EndAttack();
    }

    // Update is called once per frame.
    private void Update()
    {
        // Stop attacking and forget any saved clicks if the player dies or is missing.
        if (playerController == null || playerController.IsDead)
        {
            EndAttack();
            bufferTimer = 0f;
            return;
        }
        // Left click to attack.
        if (Input.GetKeyDown(KeyCode.Mouse0)) bufferTimer = attackBufferTime;
        // End the attack when its timer runs out.
        if (isAttacking || isArielAttacking)
        {
            attackTimer -= Time.deltaTime;
            if (attackTimer <= 0f) EndAttack();
        }
        // If a click is saved, wait until the current attack finishes before attacking again.
        if (!isAttacking && !isArielAttacking && bufferTimer > 0f)
        {
            bufferTimer = 0f;
            // Use a ground attack if standing on the floor, otherwise use an air attack.
            isAttacking = playerController.GetIsGrounded();
            isArielAttacking = !isAttacking;
            // Set the timer for the type of attack we are using.
            attackTimer = isAttacking ? attackDuration : arielAttackDuration;
            // Clear the list so enemies can be hit again on the next swing.
            hitEnemies.Clear();
            // Tell the Animator which attack to play.
            playerAnim.SetBool("isAttacking", isAttacking);
            if (aerialParameter != null) playerAnim.SetBool(aerialParameter, isArielAttacking);
            // Both attack types use the same hitbox.
            meleeAttackHitbox.SetActive(true);
        }
        // Forget the saved click when its timer runs out.
        bufferTimer = Mathf.Max(0f, bufferTimer - Time.deltaTime);
    }

    // Finish the attack, turn off the hitbox and stop the attack animations.
    private void EndAttack()
    {
        isAttacking = isArielAttacking = false;
        if (meleeAttackHitbox != null) meleeAttackHitbox.SetActive(false);
        if (playerAnim != null)
        {
            playerAnim.SetBool("isAttacking", false);
            if (aerialParameter != null) playerAnim.SetBool(aerialParameter, false);
        }
    }

    // Stop attacking if this script is disabled.
    private void OnDisable() => EndAttack();
    // Check objects that enter the hitbox or are already touching it.
    private void OnTriggerEnter2D(Collider2D other) => TryHit(other);
    private void OnTriggerStay2D(Collider2D other) => TryHit(other);

    // Check if the attack hit a panel or an enemy.
    private void TryHit(Collider2D other)
    {
        // Only deal damage while attacking.
        if (!isAttacking && !isArielAttacking) return;
        // Look for the breakable wall script on the object or its parent.
        BreakableWall wall = other.GetComponentInParent<BreakableWall>();
        if (wall != null)
        {
            // Pass false because this is not a dash. BreakableWall decides if it can break.
            wall.TryBreak(false);
            return;
        }
        // Ignore objects that are not tagged Enemy.
        if (!other.CompareTag("Enemy")) return;
        EnemyControl enemy = other.GetComponentInParent<EnemyControl>();
        // Add returns true if this enemy has not been hit during this attack yet.
        // Let EnemyControl handle the damage and death effects.
        if (enemy != null && hitEnemies.Add(enemy)) enemy.TakeDamage();
    }
}
