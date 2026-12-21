using TMPro;
using UnityEngine;

public class ScoreUI : MonoBehaviour
{
    private const string DefaultScoreFormat = "{0}";
    private const string DefaultBestFormat = "BEST: {0}";

    [Header("References")]
    [SerializeField] private ScoreManager scoreManager;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI highScoreText;

    [Header("Formatting")]
    [SerializeField] private string scoreFormat = DefaultScoreFormat;
    [SerializeField] private string highScoreFormat = DefaultBestFormat;

    private void OnEnable()
    {
        if (scoreManager == null)
        {
            return;
        }

        scoreManager.OnScoreChanged += UpdateScoreText;
        scoreManager.OnHighScoreChanged += UpdateHighScoreText;

        UpdateScoreText(scoreManager.CurrentScore);
        UpdateHighScoreText(scoreManager.HighScore);
    }

    private void OnDisable()
    {
        if (scoreManager == null)
        {
            return;
        }

        scoreManager.OnScoreChanged -= UpdateScoreText;
        scoreManager.OnHighScoreChanged -= UpdateHighScoreText;
    }

    private void UpdateScoreText(int newScore)
    {
        if (scoreText != null)
        {
            scoreText.text = string.Format(scoreFormat, newScore);
        }
    }

    private void UpdateHighScoreText(int newHighScore)
    {
        if (highScoreText != null)
        {
            highScoreText.text = string.Format(highScoreFormat, newHighScore);
        }
    }
}