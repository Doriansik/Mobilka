using UnityEngine;
using UnityEngine.Pool;

public class PlayerShooter : MonoBehaviour
{
    private const float DefaultFireCooldown = 0.25f;
    private const float DefaultSpawnOffsetY = -1f;
    private const int DefaultPoolCapacity = 16;
    private const int MaxPoolSize = 32;
    private const int LeftMouseButton = 0;

    [Header("References")]
    [SerializeField] private Projectile projectilePrefab;
    [SerializeField] private Transform firePoint;

    [Header("Weapon Settings")]
    [SerializeField] private float fireCooldown = DefaultFireCooldown;
    [SerializeField] private float spawnOffsetY = DefaultSpawnOffsetY;

    private ObjectPool<Projectile> projectilePool;
    private float nextFireTime;

    private void Awake()
    {
        InitializeProjectilePool();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
        {
            return;
        }

        if (IsFireInputTriggered() && Time.time >= nextFireTime)
        {
            Fire();
            nextFireTime = Time.time + fireCooldown;
        }
    }

    private void InitializeProjectilePool()
    {
        if (projectilePrefab == null)
        {
            return;
        }

        projectilePool = new ObjectPool<Projectile>(
            createFunc: CreateProjectile,
            actionOnGet: OnGetProjectile,
            actionOnRelease: OnReleaseProjectile,
            actionOnDestroy: DestroyProjectile,
            collectionCheck: false,
            defaultCapacity: DefaultPoolCapacity,
            maxSize: MaxPoolSize
        );
    }

    private Projectile CreateProjectile()
    {
        Projectile instance = Instantiate(projectilePrefab);
        return instance;
    }

    private void OnGetProjectile(Projectile projectile)
    {
        projectile.gameObject.SetActive(true);
    }

    private void OnReleaseProjectile(Projectile projectile)
    {
        projectile.gameObject.SetActive(false);
    }

    private void DestroyProjectile(Projectile projectile)
    {
        if (projectile != null)
        {
            Destroy(projectile.gameObject);
        }
    }

    private bool IsFireInputTriggered()
    {
        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        {
            return true;
        }

#if UNITY_EDITOR
        if (Input.GetMouseButtonDown(LeftMouseButton) || Input.GetKeyDown(KeyCode.Space))
        {
            return true;
        }
#endif

        return false;
    }

    private void Fire()
    {
        if (projectilePool == null)
        {
            return;
        }

        Projectile projectile = projectilePool.Get();
        Vector3 spawnPosition = CalculateSpawnPosition();
        projectile.transform.SetPositionAndRotation(spawnPosition, projectilePrefab.transform.rotation);
    }

    private Vector3 CalculateSpawnPosition()
    {
        if (firePoint != null)
        {
            return firePoint.position;
        }

        return transform.position + new Vector3(0f, spawnOffsetY, 0f);
    }
}