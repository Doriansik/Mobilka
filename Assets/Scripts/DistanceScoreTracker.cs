using UnityEngine;

public class DistanceScoreTracker : MonoBehaviour
{
    private const float DefaultPointsPerUnit = 10f;

    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private ScoreManager scoreManager;
    [SerializeField] private ObstacleCollisionHandler playerCollisionHandler;

    [Header("Scoring Settings")]
    [SerializeField] private float pointsPerUnit = DefaultPointsPerUnit;

    private float lowestReachedY;
    private float accumulatedPoints;
    private bool isTracking = true;

    private void OnEnable()
    {
        if (playerCollisionHandler != null)
        {
            playerCollisionHandler.OnObstacleHit += StopTracking;
        }
    }

    private void OnDisable()
    {
        if (playerCollisionHandler != null)
        {
            playerCollisionHandler.OnObstacleHit -= StopTracking;
        }
    }

    private void Start()
    {
        if (player != null)
        {
            lowestReachedY = player.position.y;
        }
    }

    private void Update()
    {
        if (!isTracking || player == null || scoreManager == null)
        {
            return;
        }

        float currentY = player.position.y;
        if (currentY >= lowestReachedY)
        {
            return;
        }

        float distanceFallen = lowestReachedY - currentY;
        lowestReachedY = currentY;

        accumulatedPoints += distanceFallen * pointsPerUnit;
        int wholePoints = Mathf.FloorToInt(accumulatedPoints);

        if (wholePoints > 0)
        {
            accumulatedPoints -= wholePoints;
            scoreManager.AddPoints(wholePoints);
        }
    }

    private void StopTracking()
    {
        isTracking = false;
    }

    public void ResumeTracking()
    {
        if (player != null)
        {
            lowestReachedY = player.position.y;
        }

        isTracking = true;
    }
}