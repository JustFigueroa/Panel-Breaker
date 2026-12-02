using UnityEngine;

public class EndObjective : MonoBehaviour
{
    public GameObject winPanel;

    private bool gameEnded = false;

    private void Start()
    {
        Time.timeScale = 1f;

        if (winPanel != null)
        {
            winPanel.SetActive(false);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && !gameEnded)
        {
            gameEnded = true;

            if (LevelAudioManager.instance != null)
            {
                LevelAudioManager.instance.StopOtherAudio(LevelAudioManager.instance.levelSoundEffectAudio);
                Time.timeScale = 0f;
                LevelAudioManager.instance.PlaySound(LevelAudioManager.instance.winSound, .2f);
            }

            if (winPanel != null)
            {
                winPanel.SetActive(true);
            }

            Time.timeScale = 0f;
        }
    }

    public void ResumeGame()
    {
        Time.timeScale = 1f;
        gameEnded = false;

        if (winPanel != null)
        {
            winPanel.SetActive(false);
        }
    }
    
}