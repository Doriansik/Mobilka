using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private Vector3 offset = new Vector3(0f, -3f, -10f); // kamera troche pod graczem, zeby widac bylo przeszkody
    [SerializeField] private bool followX = false;  // false = kamera jedzie tylko w dol, gracz rusza sie po ekranie
    [SerializeField] private float smoothTime = 0.1f;

    private Vector3 velocity;

    private void LateUpdate()
    {
        Vector3 target = player.position + offset;
        if (!followX)
        {
            target.x = transform.position.x;
        }

        transform.position = Vector3.SmoothDamp(transform.position, target, ref velocity, smoothTime);
    }
}
