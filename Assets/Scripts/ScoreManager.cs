using System;
using UnityEngine;

public class ScoreManager : MonoBehaviour
{
    private const string HighScorePrefKey = "HighScore";
    private const int InitialScore = 0;

    public event Action<int> OnScoreChanged;
    public event Action<int> OnHighScoreChanged;

    public int CurrentScore { get; private set; }
    public int HighScore { get; private set; }

    private void Awake()
    {
        CurrentScore = InitialScore;
        HighScore = PlayerPrefs.GetInt(HighScorePrefKey, InitialScore);
    }

    private void Start()
    {
        OnScoreChanged?.Invoke(CurrentScore);
        OnHighScoreChanged?.Invoke(HighScore);
    }

    public void AddPoints(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        CurrentScore += amount;
        OnScoreChanged?.Invoke(CurrentScore);

        if (CurrentScore > HighScore)
        {
            HighScore = CurrentScore;
            PlayerPrefs.SetInt(HighScorePrefKey, HighScore);
            PlayerPrefs.Save();
            OnHighScoreChanged?.Invoke(HighScore);
        }
    }

    public void ResetScore()
    {
        CurrentScore = InitialScore;
        OnScoreChanged?.Invoke(CurrentScore);
    }

    [ContextMenu("Reset High Score")]
    public void ResetHighScore()
    {
        HighScore = InitialScore;
        PlayerPrefs.DeleteKey(HighScorePrefKey);
        PlayerPrefs.Save();
        OnHighScoreChanged?.Invoke(HighScore);
    }
}