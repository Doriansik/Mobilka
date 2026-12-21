using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class GyroMovement : MonoBehaviour
{
    private const float DefaultMoveSpeed = 12f;
    private const float DefaultMinBound = -4f;
    private const float DefaultMaxBound = 4f;
    private const float DefaultStartFallSpeed = 3f;
    private const float DefaultGrowthRate = 0.05f;
    private const float DefaultMaxFallSpeed = 40f;
    private const float DirectionNormal = 1f;
    private const float DirectionInverted = -1f;

    [Header("References")]
    [SerializeField] private Rigidbody targetRigidbody;

    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = DefaultMoveSpeed;
    [SerializeField] private bool invertX = false;
    [SerializeField] private bool invertZ = false;
    [SerializeField] private bool syncRotationWithGyro = false;

    [Header("Play Area Bounds")]
    [SerializeField] private float minX = DefaultMinBound;
    [SerializeField] private float maxX = DefaultMaxBound;
    [SerializeField] private float minZ = DefaultMinBound;
    [SerializeField] private float maxZ = DefaultMaxBound;

    [Header("Exponential Fall")]
    [SerializeField] private float startFallSpeed = DefaultStartFallSpeed;
    [SerializeField] private float growthRate = DefaultGrowthRate;
    [SerializeField] private float maxFallSpeed = DefaultMaxFallSpeed;

    private IMovementInput movementInput;
    private float elapsedFallTime;

    private void Awake()
    {
        if (targetRigidbody == null)
        {
            targetRigidbody = GetComponent<Rigidbody>();
        }

        InitializeInputProvider();
    }

    private void InitializeInputProvider()
    {
#if UNITY_EDITOR
        movementInput = new EditorKeyboardInput();
#else
        movementInput = new MobileGyroInput();
#endif
    }

    private void FixedUpdate()
    {
        if (syncRotationWithGyro)
        {
            targetRigidbody.MoveRotation(movementInput.GetDeviceRotation());
        }

        Vector2 planarVelocity = CalculatePlanarVelocity();
        float currentFallSpeed = CalculateFallSpeed();

        planarVelocity = ApplyBoundaryConstraints(planarVelocity);

        targetRigidbody.linearVelocity = new Vector3(
            planarVelocity.x,
            -currentFallSpeed,
            planarVelocity.y
        );
    }

    private Vector2 CalculatePlanarVelocity()
    {
        Vector2 tilt = movementInput.GetTiltInput();
        float dirX = invertX ? DirectionInverted : DirectionNormal;
        float dirZ = invertZ ? DirectionInverted : DirectionNormal;

        return new Vector2(
            tilt.x * moveSpeed * dirX,
            tilt.y * moveSpeed * dirZ
        );
    }

    private float CalculateFallSpeed()
    {
        elapsedFallTime += Time.fixedDeltaTime;
        float exponentialSpeed = startFallSpeed * Mathf.Exp(growthRate * elapsedFallTime);
        return Mathf.Min(exponentialSpeed, maxFallSpeed);
    }

    private Vector2 ApplyBoundaryConstraints(Vector2 velocity)
    {
        Vector3 currentPosition = targetRigidbody.position;

        if ((currentPosition.x <= minX && velocity.x < 0f) || (currentPosition.x >= maxX && velocity.x > 0f))
        {
            velocity.x = 0f;
        }

        if ((currentPosition.z <= minZ && velocity.y < 0f) || (currentPosition.z >= maxZ && velocity.y > 0f))
        {
            velocity.y = 0f;
        }

        Vector3 clampedPosition = new Vector3(
            Mathf.Clamp(currentPosition.x, minX, maxX),
            currentPosition.y,
            Mathf.Clamp(currentPosition.z, minZ, maxZ)
        );

        if (clampedPosition != currentPosition)
        {
            targetRigidbody.MovePosition(clampedPosition);
        }

        return velocity;
    }

    public void RecalibrateInput()
    {
        movementInput?.Calibrate();
    }

    public void ResetFallSpeed()
    {
        elapsedFallTime = 0f;
    }
}