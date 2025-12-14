using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;

public class GameManager3D : MonoBehaviour
{
    public static GameManager3D Instance;

    public TMP_Text scoreText;
    public GameObject gameOverPanel;
    public GameObject controlsText;       // Reference to "Press Space"
    public GameObject restartButton;      // Reference to Restart Button

    private int score = 0;
    private bool isGameOver = false;
    private bool gameStarted = false;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f; // Ensure game is unpaused on load
    }

    void Update()
    {
        if (!gameStarted && Input.GetKeyDown(KeyCode.Space))
        {
            gameStarted = true;
            controlsText.SetActive(false); // Hide instructions after first flap
        }
    }

    public void AddScore()
    {
        if (!isGameOver)
        {
            score++;
            scoreText.text = "Score: " + score;
        }
    }

    public void GameOver()
    {
        if (!isGameOver)
        {
            isGameOver = true;
            StartCoroutine(SmoothGameOver());
        }
    }

    private IEnumerator SmoothGameOver()
    {
        float duration = 0.5f;
        float elapsed = 0f;

        // Stop the pipe spawner
        PipeSpawner3D spawner = FindObjectOfType<PipeSpawner3D>();
        if (spawner != null)
        {
            spawner.StopSpawning();
        }

        // Smoothly slow down the game
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float slowdown = Mathf.Lerp(1f, 0.3f, elapsed / duration);
            Time.timeScale = slowdown;
            yield return null;
        }

        Time.timeScale = 0.3f;

        gameOverPanel.SetActive(true);

        if (restartButton != null)
        {
            restartButton.SetActive(true);
        }
    }

    public void RestartGame()
    {
        Time.timeScale = 1f; // Fully unpause
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public bool IsGameOver()
    {
        return isGameOver;
    }
}
