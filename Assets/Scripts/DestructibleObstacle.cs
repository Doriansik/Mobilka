using System;
using UnityEngine;

public class DestructibleObstacle : MonoBehaviour, IDestructible
{
    public event Action OnDestroyed;

    public void DestroyObject()
    {
        OnDestroyed?.Invoke();
        gameObject.SetActive(false);
    }
}