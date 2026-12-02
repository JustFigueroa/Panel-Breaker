using UnityEngine;

public class ActivateSmog : MonoBehaviour
{
    [SerializeField] private GameObject[] smogObjects;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            foreach (GameObject smog in smogObjects)
            {
                smog.SetActive(true);
            }
        }
    }
}
