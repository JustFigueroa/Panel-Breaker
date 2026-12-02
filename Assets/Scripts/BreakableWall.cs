using UnityEngine;

public class BreakableWall : MonoBehaviour
{
    [Header("What can break this wall?")]
    public bool breakOnDash = true;
    public bool breakOnAttack = false;

    // Enable only on the panel separating the ready room from combat.
    public bool startsLevel = false;

    [Header("Optional effects")]
    public GameObject breakEffect;
    public AudioClip breakSound;
    [Range(0f, 1f)] public float soundVolume = 1f;
    public float effectLifetime = 3f;
    private bool broken;

    public bool TryBreak(bool fromDash)
    {
        if (broken || (fromDash ? !breakOnDash : !breakOnAttack))
            return false;
        broken = true;

        // Start the countdown only after a successful break.
        if (startsLevel)
            ComicPageLevelManager.Instance?.StartLevel();

        // Remove the physical obstacle immediately, before Destroy runs.
        foreach (Collider2D col in GetComponentsInChildren<Collider2D>(true))
            col.enabled = false;
        foreach (Renderer visual in GetComponentsInChildren<Renderer>(true))
            visual.enabled = false;

        if (breakEffect != null)
        {
            GameObject effect = Instantiate(breakEffect, transform.position, Quaternion.identity);
            Destroy(effect, Mathf.Max(0.1f, effectLifetime));
        }
        if (breakSound != null)
            AudioSource.PlayClipAtPoint(breakSound, transform.position, soundVolume);

        Destroy(gameObject);
        return true;
    }
}
