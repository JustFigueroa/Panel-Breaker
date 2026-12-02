using UnityEngine;

// Plays the alien death effect and sound, then removes the alien from the scene.
public class EnemyDeathEffect : MonoBehaviour
{
    // These effects are optional and can be assigned in the Inspector.
    [Header("Optional FX")]
    public GameObject deathEffect;
    public AudioClip deathSound;
    [Range(0f, 1f)] public float soundVolume = 1f;
    // How long the spawned effect stays in the scene.
    public float effectLifetime = 2f;

    [Header("How this enemy is removed")]
    public bool disableCollidersBeforeDestroy = true;
    public bool hideRenderersBeforeDestroy = true;

    // Prevent the death effect from playing more than once.
    private bool dead;

    // Called when the enemy dies.
    public void PlayDeathEffectAndDestroy()
    {
        if (dead) return;
        dead = true;

        // Stop the dead enemy from interacting with the player or other objects.
        if (disableCollidersBeforeDestroy)
        {
            foreach (Collider2D col in GetComponentsInChildren<Collider2D>(true))
                col.enabled = false;
        }

        // Hide the enemy right away, including any visible child objects.
        if (hideRenderersBeforeDestroy)
        {
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
                r.enabled = false;
        }

        // Spawn the effect at the enemy position so it can play after the enemy is gone.
        if (deathEffect != null)
        {
            GameObject fx = Instantiate(deathEffect, transform.position, Quaternion.identity);
            Destroy(fx, Mathf.Max(0.1f, effectLifetime));
        }

        // Play the sound separately so destroying the enemy does not cut it off.
        if (deathSound != null)
            AudioSource.PlayClipAtPoint(deathSound, transform.position, soundVolume);

        // Remove the enemy after setting up its death effects.
        Destroy(gameObject);
    }
}
