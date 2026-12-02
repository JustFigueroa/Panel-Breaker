using UnityEngine;

// Removes temporary objects, such as particle effects, after a set amount of time.
public class AutoDestroyAfterSeconds : MonoBehaviour
{
    // How long the object stays in the scene, in seconds.
    public float life = 1.5f;

    // Start the countdown whenever this object is enabled.
    private void OnEnable()
    {
        // Use a small minimum delay so the lifetime is never zero or negative.
        Destroy(gameObject, Mathf.Max(0.01f, life));
    }
}
