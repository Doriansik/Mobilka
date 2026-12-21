using UnityEngine;

public class ShipTiltVisual : MonoBehaviour
{
    private const float DefaultMaxTiltAngle = 25f;
    private const float DefaultTiltSmoothSpeed = 10f;
    private const float DefaultMaxReferenceSpeed = 12f;
    private const float MinimumReferenceSpeed = 0.01f;
    private const float NormalSign = 1f;
    private const float InvertedSign = -1f;

    [Header("References")]
    [SerializeField] private Rigidbody playerRigidbody;

    [Header("Tilt Settings")]
    [SerializeField] private float maxTiltAngle = DefaultMaxTiltAngle;
    [SerializeField] private float tiltSmoothSpeed = DefaultTiltSmoothSpeed;
    [SerializeField] private float maxReferenceSpeed = DefaultMaxReferenceSpeed;

    [Header("Axis Direction")]
    [SerializeField] private bool invertRollX = true;
    [SerializeField] private bool invertPitchZ = false;

    private Quaternion initialLocalRotation;

    private void Awake()
    {
        initialLocalRotation = transform.localRotation;

        if (playerRigidbody == null)
        {
            playerRigidbody = GetComponentInParent<Rigidbody>();
        }
    }

    private void LateUpdate()
    {
        if (playerRigidbody == null)
        {
            return;
        }

        Quaternion targetRotation = CalculateTargetRotation();
        transform.localRotation = Quaternion.Slerp(
            transform.localRotation,
            targetRotation,
            tiltSmoothSpeed * Time.deltaTime
        );
    }

    private Quaternion CalculateTargetRotation()
    {
        Vector3 velocity = playerRigidbody.linearVelocity;
        float safeMaxSpeed = Mathf.Max(maxReferenceSpeed, MinimumReferenceSpeed);

        float normalizedX = Mathf.Clamp(velocity.x / safeMaxSpeed, -1f, 1f);
        float normalizedZ = Mathf.Clamp(velocity.z / safeMaxSpeed, -1f, 1f);

        float rollSign = invertRollX ? InvertedSign : NormalSign;
        float pitchSign = invertPitchZ ? InvertedSign : NormalSign;

        float angleZ = normalizedX * maxTiltAngle * rollSign;
        float angleX = normalizedZ * maxTiltAngle * pitchSign;

        Quaternion tiltOffset = Quaternion.Euler(angleX, 0f, angleZ);
        return initialLocalRotation * tiltOffset;
    }
}