using UnityEngine;

public class GyroMovement : MonoBehaviour
{
    [SerializeField] private Rigidbody rb;
    [SerializeField] private float moveSpeed;

    [SerializeField] private bool invertX = false;
    [SerializeField] private bool invertZ = false;

    [Header("Granice ruchu (takie same jak w ObstacleSpawner)")]
    [SerializeField] private float minX = -4f;
    [SerializeField] private float maxX = 4f;
    [SerializeField] private float minZ = -4f;
    [SerializeField] private float maxZ = 4f;

    [Header("Spadanie (wykladnicze)")]
    [SerializeField] private float startFallSpeed = 3f;  // predkosc spadania na starcie
    [SerializeField] private float growthRate = 0.05f;   // o ile % na sekunde rosnie predkosc (0.05 = 5%/s)
    [SerializeField] private float maxFallSpeed = 40f;   // limit, zeby predkosc nie rosla w nieskonczonosc

    private Gyroscope gyroscope;
    private float fallTime;


    private void Awake()
    {
        gyroscope = Input.gyro;
        gyroscope.enabled = true;
    }

    private void FixedUpdate()
    {
        // obrot przez Rigidbody, nie przez transform - ustawianie transform "teleportuje" kule i psuje kolizje
        rb.MoveRotation(gyroscope.attitude);

        // przechylenie telefonu z akcelerometru: x = lewo/prawo, y = przod/tyl (-1..1)
        Vector3 tilt = Input.acceleration;
        float velocityX = tilt.x * moveSpeed * (invertX ? -1f : 1f);
        float velocityZ = tilt.y * moveSpeed * (invertZ ? -1f : 1f);

        // v(t) = v0 * e^(k*t)
        fallTime += Time.fixedDeltaTime;
        float fallSpeed = Mathf.Min(startFallSpeed * Mathf.Exp(growthRate * fallTime), maxFallSpeed);

        // nie wypuszczaj gracza poza obszar, w ktorym spawnuja sie przeszkody
        Vector3 p = rb.position;
        if ((p.x <= minX && velocityX < 0f) || (p.x >= maxX && velocityX > 0f)) velocityX = 0f;
        if ((p.z <= minZ && velocityZ < 0f) || (p.z >= maxZ && velocityZ > 0f)) velocityZ = 0f;
        if (p.x < minX || p.x > maxX || p.z < minZ || p.z > maxZ)
        {
            rb.position = new Vector3(Mathf.Clamp(p.x, minX, maxX), p.y, Mathf.Clamp(p.z, minZ, maxZ));
        }

        // X = lewo/prawo, Z = gora/dol ekranu (kamera patrzy z gory), Y = spadanie
        rb.linearVelocity = new Vector3(velocityX, -fallSpeed, velocityZ);
    }
}
