using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class ComicPageLevelManager : MonoBehaviour
{
    // Allows enemies to notify the level manager when they die.
    public static ComicPageLevelManager Instance { get; private set; }

    [Header("Level Settings")]
    public float levelTime = 60f;
    public float victoryDelay = 1f;
    private bool victoryPending = false;
    public bool freezeTimeOnEnd = true;
    public PlayerController player;
    public bool waitForStartPanel = true;
    public bool LevelStarted { get; private set; }

    // Keep track of the timer and the aliens in this comic page.
    private float timer;
    private int totalEnemies;
    private int remainingEnemies;
    private bool levelEnded;
    private bool won;

    public int TotalEnemies => totalEnemies;
    public string ResultMessage { get; private set; } = "";
    public int EnemyCount => remainingEnemies;
    public float TimeRemaining => timer;
    public bool LevelEnded => levelEnded;
    public bool Won => won;

    private void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
    }

    private void Start()
    {
        // Count all active aliens already placed in the scene.
        totalEnemies = FindObjectsByType<EnemyControl>(FindObjectsSortMode.None).Length;
        remainingEnemies = totalEnemies;
        timer = levelTime;
        LevelStarted = !waitForStartPanel;
        ResultMessage = LevelStarted ? "" : "READY - Break the panel to begin";

        if (player == null)
            player = FindFirstObjectByType<PlayerController>();


    }

    private void Update()
    {
        // R restarts the page at any time, even after a win or loss.
        if (Input.GetKeyDown(KeyCode.R))
        {
            RestartLevel();
            return;
        }

        // Stop the countdown once the level is over.
        if (levelEnded || victoryPending) return;

        // Let the player practice without spending time.
        if (!LevelStarted) return;

        // Count down without going below zero.
        timer = Mathf.Max(0f, timer - Time.deltaTime);

        // Losing takes priority if the player dies or runs out of time.
        if (player != null && player.IsDead)
            EndLevel(false, "YOU DIED");
        else if (timer <= 0f)
            EndLevel(false, "TIME UP");
        // An empty test scene should not automatically count as a win.
        else if (totalEnemies > 0 && remainingEnemies == 0)
        {
            victoryPending = true;
            StartCoroutine(DelayedVictory());
        }

    }

    // Called only when the starting panel is successfully broken.
    public void StartLevel()
    {
        if (LevelStarted || levelEnded) return;
        LevelStarted = true;
        ResultMessage = "";
    }

    // EnemyControl calls this once whenever an alien is eliminated.
    public void EnemyKilled()
    {
        remainingEnemies = Mathf.Max(0, remainingEnemies - 1);
    }

    // allow the player to land before ending the level (fix glitch)
    private IEnumerator DelayedVictory()
    {
        yield return new WaitForSeconds(victoryDelay);

        // wait until the player lands on the ground.
        while (player != null && !player.GetIsGrounded())
        {
            if (player.IsDead)
            {
                EndLevel(false, "YOU DIED");
                yield break;
            }

            yield return null;
        }

        if (player != null && player.IsDead)
            EndLevel(false, "YOU DIED");
        else
            EndLevel(true, "PAGE CLEARED");
    }

    // Show the result and optionally pause the game.
    private void EndLevel(bool didWin, string message)
    {
        levelEnded = true;
        won = didWin;
        ResultMessage = message + " - Press R to restart";
        if (freezeTimeOnEnd) Time.timeScale = 0f;
    }

    // Public so a UI Button can call this from its On Click event.
    public void RestartLevel()
    {
        // Resume time before reloading a paused level.
        Time.timeScale = 1f;

        // Reload the current scene to restore enemies, panels, health and timer.
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // another option for like a main menu select thing
    public void ReturnToLevelSelect()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Level Select");
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
