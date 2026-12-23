using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Umbral Veil training turret (Trefoil Sanctum 18) supporting both horizontal <see cref="TurretMode.ProjectileStream"/>
/// and vertical <see cref="TurretMode.FallingCurtain"/> streams using <see cref="PoolManager"/>.
/// </summary>
public class PracticeTurret : MonoBehaviour
{
    public enum TurretMode
    {
        ProjectileStream = 0,
        FallingCurtain = 1
    }

    [Header("Turret Configuration")]
    [SerializeField] private TurretMode mode = TurretMode.ProjectileStream;
    [SerializeField] private Transform muzzlePoint;
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Vector2 fireDirection = Vector2.right;
    [SerializeField] private float projectileSpeed = 12f;
    [SerializeField] private float fireInterval = 0.9f;
    [SerializeField] private float maxTravelDistance = 26f;
    [SerializeField] private int damage = 0;

    [Header("Visuals & Audio")]
    [SerializeField] private Transform visualRoot;
    [SerializeField] private Animator turretAnimator;
    [SerializeField] private bool autoOrientVisual = true;
    [SerializeField] private SoundCue shootCue;

    private float fireTimer;
    private float recoilTimer;
    private Vector3 visualBaseScale = Vector3.one;

    private void Awake()
    {
        if (muzzlePoint == null) muzzlePoint = transform;
        if (visualRoot != null)
        {
            visualBaseScale = visualRoot.localScale;
            OrientVisual();
        }
    }

    private void Start()
    {
        if (PoolManager.HasInstance && projectilePrefab != null)
        {
            PoolManager.Instance.Prewarm(projectilePrefab, 8);
        }
        fireTimer = 0.05f;
    }

    /// <summary>
    /// Configures turret parameters programmatically (for tests).
    /// </summary>
    public void Configure(
        TurretMode turretMode,
        GameObject prefab,
        Vector2 direction,
        float speed,
        float interval,
        float travelLimit,
        int hitDamage = 0)
    {
        mode = turretMode;
        projectilePrefab = prefab;
        fireDirection = direction;
        projectileSpeed = speed;
        fireInterval = Mathf.Max(0.05f, interval);
        maxTravelDistance = travelLimit;
        damage = hitDamage;
        OrientVisual();
    }

    private void OrientVisual()
    {
        if (!autoOrientVisual || visualRoot == null) return;
        Vector2 dir = mode == TurretMode.FallingCurtain
            ? Vector2.down
            : (fireDirection.sqrMagnitude > 0.001f ? fireDirection.normalized : Vector2.right);
        // PlantTurret sprite faces +Y (up) by default, so -90 deg from Atan2 aligns +Y with dir
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
        visualRoot.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void Update()
    {
        if (recoilTimer > 0f && visualRoot != null)
        {
            recoilTimer = Mathf.Max(0f, recoilTimer - Time.deltaTime);
            float t = recoilTimer / 0.14f;
            visualRoot.localScale = new Vector3(
                visualBaseScale.x * (1f + t * 0.14f),
                visualBaseScale.y * (1f - t * 0.12f),
                visualBaseScale.z);
        }

        if (projectilePrefab == null) return;

        fireTimer -= Time.deltaTime;
        if (fireTimer <= 0f)
        {
            fireTimer = Mathf.Max(0.05f, fireInterval);
            SpawnProjectile();
        }
    }

    /// <summary>
    /// Spawns one pooled projectile immediately.
    /// </summary>
    public PracticeTurretProjectile SpawnProjectile()
    {
        if (projectilePrefab == null) return null;

        Vector3 spawnPos = muzzlePoint != null ? muzzlePoint.position : transform.position;
        Vector2 dir = mode == TurretMode.FallingCurtain
            ? Vector2.down
            : (fireDirection.sqrMagnitude > 0.001f ? fireDirection.normalized : Vector2.right);

        GameObject go = PoolManager.HasInstance
            ? PoolManager.Instance.Spawn(projectilePrefab, spawnPos, Quaternion.identity)
            : Instantiate(projectilePrefab, spawnPos, Quaternion.identity);

        if (go != null && go.TryGetComponent(out PracticeTurretProjectile proj))
        {
            proj.Launch(dir, projectileSpeed, maxTravelDistance, damage);
            if (turretAnimator != null)
            {
                turretAnimator.Play("Shoot", 0, 0f);
            }
            recoilTimer = 0.14f;
            if (shootCue.IsValid && AudioManager.HasInstance && mode == TurretMode.ProjectileStream)
            {
                AudioManager.Instance.PlayAtPosition(shootCue, spawnPos);
            }
            return proj;
        }

        return null;
    }
}
