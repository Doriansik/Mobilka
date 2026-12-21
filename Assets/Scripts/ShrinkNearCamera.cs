using System;
using UnityEngine;

public class ShrinkNearCamera : MonoBehaviour
{
    private const float DefaultNearDistance = 10f;
    private const float DefaultFarDistance = 25f;
    private const float FullScaleFactor = 1f;
    private const float HiddenScaleFactor = 0f;

    [Header("Distance Settings")]
    [SerializeField] private float nearDistance = DefaultNearDistance;
    [SerializeField] private float farDistance = DefaultFarDistance;
    [SerializeField] private bool use2DDistance = true;

    [Header("Lifecycle")]
    [SerializeField] private bool deactivateWhenHidden = true;

    public event Action OnFullyShrunk;

    private Vector3 initialScale;
    private Transform cameraTransform;
    private float lastScaleFactor = FullScaleFactor;

    private void Awake()
    {
        initialScale = transform.localScale;
        CacheMainCamera();
    }

    private void OnEnable()
    {
        lastScaleFactor = FullScaleFactor;
        transform.localScale = initialScale;
    }

    private void Update()
    {
        if (cameraTransform == null)
        {
            return;
        }

        float distance = CalculateDistanceToCamera();
        float scaleFactor = Mathf.InverseLerp(nearDistance, farDistance, distance);

        ApplyScale(scaleFactor);
        HandleVisibilityState(scaleFactor);
    }

    private void CacheMainCamera()
    {
        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            cameraTransform = mainCamera.transform;
        }
    }

    private float CalculateDistanceToCamera()
    {
        if (use2DDistance)
        {
            return Vector2.Distance(transform.position, cameraTransform.position);
        }

        return Vector3.Distance(transform.position, cameraTransform.position);
    }

    private void ApplyScale(float scaleFactor)
    {
        if (Mathf.Approximately(scaleFactor, lastScaleFactor))
        {
            return;
        }

        transform.localScale = initialScale * scaleFactor;
        lastScaleFactor = scaleFactor;
    }

    private void HandleVisibilityState(float scaleFactor)
    {
        if (scaleFactor > HiddenScaleFactor)
        {
            return;
        }

        OnFullyShrunk?.Invoke();

        if (deactivateWhenHidden)
        {
            gameObject.SetActive(false);
        }
    }

    public void SetCameraTransform(Transform targetCamera)
    {
        cameraTransform = targetCamera;
    }
}