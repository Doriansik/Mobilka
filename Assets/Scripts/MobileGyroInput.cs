using UnityEngine;

public interface IMovementInput
{
    Vector2 GetTiltInput();
    Quaternion GetDeviceRotation();
    void Calibrate();
}

public class MobileGyroInput : IMovementInput
{
    private const float DeadzoneThreshold = 0.05f;
    private readonly Gyroscope gyroscope;
    private Vector2 calibrationOffset;

    public MobileGyroInput()
    {
        gyroscope = Input.gyro;
        gyroscope.enabled = true;
        Calibrate();
    }

    public void Calibrate()
    {
        Vector3 rawAcceleration = Input.acceleration;
        calibrationOffset = new Vector2(rawAcceleration.x, rawAcceleration.y);
    }

    public Vector2 GetTiltInput()
    {
        Vector3 rawAcceleration = Input.acceleration;
        Vector2 calibratedTilt = new Vector2(rawAcceleration.x, rawAcceleration.y) - calibrationOffset;

        if (calibratedTilt.magnitude < DeadzoneThreshold)
        {
            return Vector2.zero;
        }

        return Vector2.ClampMagnitude(calibratedTilt, 1f);
    }

    public Quaternion GetDeviceRotation()
    {
        Quaternion rawAttitude = gyroscope.attitude;
        return new Quaternion(rawAttitude.x, rawAttitude.y, -rawAttitude.z, -rawAttitude.w);
    }
}

public class EditorKeyboardInput : IMovementInput
{
    private const string HorizontalAxis = "Horizontal";
    private const string VerticalAxis = "Vertical";

    public void Calibrate() { }

    public Vector2 GetTiltInput()
    {
        float x = Input.GetAxis(HorizontalAxis);
        float y = Input.GetAxis(VerticalAxis);
        return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
    }

    public Quaternion GetDeviceRotation()
    {
        return Quaternion.identity;
    }
}