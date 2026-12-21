using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public class ObstacleSpawner : MonoBehaviour
{
    private const float DefaultMinBound = -4f;
    private const float DefaultMaxBound = 4f;
    private const float DefaultSpawnDistanceBelow = 20f;
    private const float DefaultSpacingY = 5f;
    private const float DefaultDespawnDistanceAbove = 10f;
    private const float MinimumAllowedSpacingY = 0.5f;
    private const float MinRotationAngle = 0f;
    private const float MaxRotationAngle = 360f;
    private const int DefaultPoolCapacity = 16;
    private const int MaxPoolSize = 64;

    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private GameObject[] obstaclePrefabs;

    [Header("Spawn Area Bounds")]
    [SerializeField] private float minX = DefaultMinBound;
    [SerializeField] private float maxX = DefaultMaxBound;
    [SerializeField] private float minZ = DefaultMinBound;
    [SerializeField] private float maxZ = DefaultMaxBound;

    [Header("Vertical Generation")]
    [SerializeField] private float spawnDistanceBelow = DefaultSpawnDistanceBelow;
    [SerializeField] private float spacingY = DefaultSpacingY;
    [SerializeField] private float despawnDistanceAbove = DefaultDespawnDistanceAbove;

    [Header("Rotation Settings")]
    [SerializeField] private bool randomizeRotation = true;
    [SerializeField] private bool randomRotationX = true;
    [SerializeField] private bool randomRotationY = true;
    [SerializeField] private bool randomRotationZ = true;

    private readonly Queue<SpawnedObstacle> activeObstacles = new Queue<SpawnedObstacle>();
    private readonly Dictionary<int, ObjectPool<GameObject>> prefabPools = new Dictionary<int, ObjectPool<GameObject>>();
    private float nextSpawnY;

    private struct SpawnedObstacle
    {
        public readonly int PrefabIndex;
        public readonly GameObject Instance;

        public SpawnedObstacle(int prefabIndex, GameObject instance)
        {
            PrefabIndex = prefabIndex;
            Instance = instance;
        }
    }

    private void Awake()
    {
        InitializePools();
    }

    private void Start()
    {
        if (player == null)
        {
            return;
        }

        float safeSpacing = GetSafeSpacing();
        nextSpawnY = player.position.y - safeSpacing;
    }

    private void Update()
    {
        if (player == null || obstaclePrefabs == null || obstaclePrefabs.Length == 0)
        {
            return;
        }

        SpawnUpcomingObstacles();
        DespawnPassedObstacles();
    }

    private void InitializePools()
    {
        if (obstaclePrefabs == null)
        {
            return;
        }

        for (int i = 0; i < obstaclePrefabs.Length; i++)
        {
            int index = i;
            GameObject prefab = obstaclePrefabs[index];

            if (prefab == null)
            {
                continue;
            }

            prefabPools[index] = new ObjectPool<GameObject>(
                createFunc: () => Instantiate(prefab, transform),
                actionOnGet: obj => obj.SetActive(true),
                actionOnRelease: obj => obj.SetActive(false),
                actionOnDestroy: Destroy,
                collectionCheck: false,
                defaultCapacity: DefaultPoolCapacity,
                maxSize: MaxPoolSize
            );
        }
    }

    private void SpawnUpcomingObstacles()
    {
        float safeSpacing = GetSafeSpacing();
        float spawnThresholdY = player.position.y - spawnDistanceBelow;

        while (nextSpawnY > spawnThresholdY)
        {
            SpawnAtHeight(nextSpawnY);
            nextSpawnY -= safeSpacing;
        }
    }

    private void SpawnAtHeight(float heightY)
    {
        int prefabIndex = Random.Range(0, obstaclePrefabs.Length);

        if (!prefabPools.TryGetValue(prefabIndex, out ObjectPool<GameObject> pool))
        {
            return;
        }

        GameObject instance = pool.Get();
        Vector3 spawnPosition = new Vector3(
            Random.Range(minX, maxX),
            heightY,
            Random.Range(minZ, maxZ)
        );
        Quaternion spawnRotation = CalculateSpawnRotation(obstaclePrefabs[prefabIndex].transform.rotation);

        instance.transform.SetPositionAndRotation(spawnPosition, spawnRotation);
        activeObstacles.Enqueue(new SpawnedObstacle(prefabIndex, instance));
    }

    private Quaternion CalculateSpawnRotation(Quaternion defaultRotation)
    {
        if (!randomizeRotation)
        {
            return defaultRotation;
        }

        Vector3 defaultEuler = defaultRotation.eulerAngles;
        float angleX = randomRotationX ? Random.Range(MinRotationAngle, MaxRotationAngle) : defaultEuler.x;
        float angleY = randomRotationY ? Random.Range(MinRotationAngle, MaxRotationAngle) : defaultEuler.y;
        float angleZ = randomRotationZ ? Random.Range(MinRotationAngle, MaxRotationAngle) : defaultEuler.z;

        return Quaternion.Euler(angleX, angleY, angleZ);
    }

    private void DespawnPassedObstacles()
    {
        float despawnThresholdY = player.position.y + despawnDistanceAbove;

        while (activeObstacles.Count > 0)
        {
            SpawnedObstacle oldest = activeObstacles.Peek();

            if (oldest.Instance == null)
            {
                activeObstacles.Dequeue();
                continue;
            }

            if (oldest.Instance.transform.position.y <= despawnThresholdY)
            {
                break;
            }

            activeObstacles.Dequeue();

            if (prefabPools.TryGetValue(oldest.PrefabIndex, out ObjectPool<GameObject> pool))
            {
                pool.Release(oldest.Instance);
            }
            else
            {
                Destroy(oldest.Instance);
            }
        }
    }

    private float GetSafeSpacing()
    {
        return Mathf.Max(spacingY, MinimumAllowedSpacingY);
    }
}