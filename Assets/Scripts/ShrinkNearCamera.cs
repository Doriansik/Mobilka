using UnityEngine;

public class ShrinkNearCamera : MonoBehaviour
{
    [SerializeField] private float nearDistance = 10f;  // przy tej odleglosci (lub blizej) obiekt znika
    [SerializeField] private float farDistance = 25f;   // przy tej odleglosci (lub dalej) obiekt ma pelny rozmiar

    private Vector3 baseScale;
    private Transform cam;

    private void Awake()
    {
        baseScale = transform.localScale;
        cam = Camera.main.transform;
    }

    private void Update()
    {
        float distance = Vector3.Distance(transform.position, cam.position);
        float t = Mathf.InverseLerp(nearDistance, farDistance, distance); // 0 = blisko, 1 = daleko
        transform.localScale = baseScale * t;

        // calkiem zmalal -> wylacz (spawner i tak usunie go pozniej)
        if (t <= 0f)
        {
            gameObject.SetActive(false);
        }
    }
}
