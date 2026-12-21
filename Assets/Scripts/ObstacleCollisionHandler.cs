using System;
using UnityEngine;

public class ObstacleCollisionHandler : MonoBehaviour
{
    private const string DefaultObstacleTag = "Obstacle";

    [Header("Detection Settings")]
    [SerializeField] private string obstacleTag = DefaultObstacleTag;

    public event Action OnObstacleHit;

    private bool hasCollided;

    private void OnCollisionEnter(Collision collision)
    {
        if (hasCollided)
        {
            return;
        }

        if (collision.gameObject.CompareTag(obstacleTag))
        {
            TriggerCollision();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasCollided)
        {
            return;
        }

        if (other.CompareTag(obstacleTag))
        {
            TriggerCollision();
        }
    }

    private void TriggerCollision()
    {
        hasCollided = true;
        OnObstacleHit?.Invoke();
    }

    public void ResetState()
    {
        hasCollided = false;
    }
}