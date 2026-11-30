using System.Collections.Generic;
using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private GameObject[] obstaclePrefabs;

    [Header("Pozycja")]
    [SerializeField] private float minX = -4f;
    [SerializeField] private float maxX = 4f;
    [SerializeField] private float minZ = -4f;
    [SerializeField] private float maxZ = 4f;
    [SerializeField] private float spawnDistanceBelow = 20f;   // jak daleko pod graczem pojawia sie przeszkoda
    [SerializeField] private float spacingY = 5f;              // odstep miedzy przeszkodami w osi Y
    [SerializeField] private float despawnDistanceAbove = 10f; // usuwanie przeszkod, ktore zostaly nad graczem

    private readonly Queue<GameObject> spawned = new Queue<GameObject>();
    private float nextSpawnY;

    private void Start()
    {
        nextSpawnY = player.position.y - spacingY;
    }

    private void Update()
    {
        // spawnuj, dopoki przeszkody nie siegaja spawnDistanceBelow pod graczem
        while (nextSpawnY > player.position.y - spawnDistanceBelow)
        {
            Spawn(nextSpawnY);
            nextSpawnY -= spacingY;
        }

        // usun przeszkody, ktore gracz juz minal
        while (spawned.Count > 0 && spawned.Peek().transform.position.y > player.position.y + despawnDistanceAbove)
        {
            Destroy(spawned.Dequeue());
        }
    }

    private void Spawn(float y)
    {
        GameObject prefab = obstaclePrefabs[Random.Range(0, obstaclePrefabs.Length)];
        Vector3 position = new Vector3(Random.Range(minX, maxX), y, Random.Range(minZ, maxZ));
        spawned.Enqueue(Instantiate(prefab, position, prefab.transform.rotation));
    }
}
