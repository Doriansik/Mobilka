using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverController : MonoBehaviour
{
    private const float PausedTimeScale = 0f;
    private const float ActiveTimeScale = 1f;

    [Header("References")]
    [SerializeField] private ObstacleCollisionHandler playerCollisionHandler;
    [SerializeField] private GameObject gameOverScreen;

    [Header("Game Over Behavior")]
    [SerializeField] private bool pauseTimeOnGameOver = true;

    private void Awake()
    {
        Time.timeScale = ActiveTimeScale;

        if (gameOverScreen != null)
        {
            gameOverScreen.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (playerCollisionHandler != null)
        {
            playerCollisionHandler.OnObstacleHit += HandleGameOver;
        }
    }

    private void OnDisable()
    {
        if (playerCollisionHandler != null)
        {
            playerCollisionHandler.OnObstacleHit -= HandleGameOver;
        }
    }

    private void HandleGameOver()
    {
        if (gameOverScreen != null)
        {
            gameOverScreen.SetActive(true);
        }

        if (pauseTimeOnGameOver)
        {
            Time.timeScale = PausedTimeScale;
        }
    }

    public void RestartGame()
    {
        Time.timeScale = ActiveTimeScale;
        int currentSceneIndex = SceneManager.GetActiveScene().buildIndex;
        SceneManager.LoadScene(currentSceneIndex);
    }
}