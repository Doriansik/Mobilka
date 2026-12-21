using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    private const float DefaultOffsetY = 12f;
    private const float DefaultSmoothTime = 0.1f;

    [Header("Target Settings")]
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, DefaultOffsetY, 0f);

    [Header("Movement Constraints")]
    [SerializeField] private bool followX = false;
    [SerializeField] private bool followZ = false;
    [SerializeField] private bool lockUpwardMovement = false;

    [Header("Damping")]
    [SerializeField] private float smoothTime = DefaultSmoothTime;

    private Vector3 currentVelocity;

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        Vector3 desiredPosition = CalculateTargetPosition();
        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPosition,
            ref currentVelocity,
            smoothTime
        );
    }

    private Vector3 CalculateTargetPosition()
    {
        Vector3 desiredPosition = target.position + offset;

        if (!followX)
        {
            desiredPosition.x = transform.position.x;
        }

        if (!followZ)
        {
            desiredPosition.z = transform.position.z;
        }

        if (lockUpwardMovement && desiredPosition.y > transform.position.y)
        {
            desiredPosition.y = transform.position.y;
        }

        return desiredPosition;
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }
}