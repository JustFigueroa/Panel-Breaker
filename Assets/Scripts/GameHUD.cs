using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Displays the timer, remaining aliens, player health, and win or lose screens.
// The level manager and player handle the actual gameplay values.
public class GameHUD : MonoBehaviour
{
    // Leave any UI field empty if you do not want to display it.
    [Header("Drag your UI objects here (all optional)")]
    public TMP_Text timerText;
    public TMP_Text alienCountText;
    public TMP_Text healthText;
    public Slider healthBar;
    public Image healthFill;
    public TMP_Text statusText;
    public GameObject winScreen;
    public GameObject loseScreen;

    // These references can be assigned in the Inspector or found automatically.
    [Header("Automatically found if left empty")]
    public ComicPageLevelManager levelManager;
    public PlayerController player;

    // Read the gameplay values without changing them.
    // Update the HUD after the regular frame updates have run.
    private void LateUpdate()
    {
        // Find the level manager and player if they have not been assigned.
        if (levelManager == null)
            levelManager = ComicPageLevelManager.Instance;
        if (player == null && levelManager != null)
            player = levelManager.player;

        if (levelManager != null)
        {
            // Round up and display the remaining time as minutes and seconds.
            int seconds = Mathf.CeilToInt(levelManager.TimeRemaining);
            if (timerText != null)
                timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
            // Show how many aliens are left out of the original total.
            if (alienCountText != null)
                alienCountText.text = $"{levelManager.EnemyCount} / {levelManager.TotalEnemies}";
            // Display the current level message and show the appropriate end screen.
            if (statusText != null)
                statusText.text = levelManager.ResultMessage;
            if (winScreen != null)
                winScreen.SetActive(levelManager.LevelEnded && levelManager.Won);
            if (loseScreen != null)
                loseScreen.SetActive(levelManager.LevelEnded && !levelManager.Won);
        }

        // Skip the health display if there is no player to read from.
        if (player == null) return;
        float health = player.CurrentHealth;
        // Show health as a number out of 100.
        if (healthText != null)
            healthText.text = $"{Mathf.CeilToInt(health)} / 100";
        // Update the standard health bar without triggering slider change events.
        if (healthBar != null)
        {
            healthBar.minValue = 0f;
            healthBar.maxValue = 100f;
            healthBar.SetValueWithoutNotify(health);
        }
        // A custom illustrated fill can replace the standard slider.
        // A filled image uses a value from 0 (empty) to 1 (full).
        if (healthFill != null)
            healthFill.fillAmount = health / 100f;
    }
}
