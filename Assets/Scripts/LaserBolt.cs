using UnityEngine;

// Pojedynczy pocisk laserowy: leci ze stala predkoscia (kosmos - bez grawitacji), po czasie znika.
// Sam efekt - bez kolizji i trafien.
public class LaserBolt : MonoBehaviour
{
    private Vector3 velocity;
    private float lifeLeft;

    public void Init(Vector3 velocity, float lifetime)
    {
        this.velocity = velocity;
        lifeLeft = lifetime;
    }

    private void Update()
    {
        transform.position += velocity * Time.deltaTime;

        lifeLeft -= Time.deltaTime;
        if (lifeLeft <= 0f)
        {
            Destroy(gameObject);
        }
    }
}
