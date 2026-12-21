using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Projectile : MonoBehaviour
{
    private const float DefaultSpeed = 35f;
    private const float DefaultMaxLifetime = 2f;

    [Header("Ballistics")]
    [SerializeField] private float speed = DefaultSpeed;
    [SerializeField] private float maxLifetime = DefaultMaxLifetime;

    private float remainingLifetime;

    private void OnEnable()
    {
        remainingLifetime = maxLifetime;
    }

    private void Update()
    {
        MoveDownward();
        UpdateLifetime();
    }

    private void MoveDownward()
    {
        transform.Translate(Vector3.down * (speed * Time.deltaTime), Space.World);
    }

    private void UpdateLifetime()
    {
        remainingLifetime -= Time.deltaTime;
        if (remainingLifetime <= 0f)
        {
            Deactivate();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent(out IDestructible destructible))
        {
            destructible.DestroyObject();
            Deactivate();
        }
    }

    private void Deactivate()
    {
        gameObject.SetActive(false);
    }
}