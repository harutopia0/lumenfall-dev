using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Coordinates Hollow Knight-style Hard Land VFX: single ground impact-lines flash,
/// back and front expanding dust clouds, and flung physical rock debris particles.
/// </summary>
[RequireComponent(typeof(PooledObject))]
public class HardLandEffectVFX : MonoBehaviour, IPoolable
{
    [Header("Lifecycle")]
    [SerializeField] private float recycleDuration = 1.5f;

    [Header("Impact Lines")]
    [SerializeField] private SpriteRenderer impactLinesRenderer;
    [SerializeField] private Animator impactLinesAnimator;
    [SerializeField] private float impactLinesDuration = 0.16f;

    [Header("Dust Clouds")]
    [SerializeField] private ParticleSystem dustBackParticles;
    [SerializeField] private ParticleSystem dustFrontParticles;

    [Header("Rock Debris")]
    [SerializeField] private GameObject rockDebrisPrefab;
    [SerializeField] private Vector3 rockSpawnOffset = new Vector3(0f, 0.15f, 0f);
    [SerializeField] private int rockCountMinPerSide = 2;
    [SerializeField] private int rockCountMaxPerSide = 3;
    [SerializeField] private float rockSpeedMin = 12f;
    [SerializeField] private float rockSpeedMax = 15f;
    [SerializeField] private float leftAngleMin = 95f;
    [SerializeField] private float leftAngleMax = 140f;
    [SerializeField] private float rightAngleMin = 40f;
    [SerializeField] private float rightAngleMax = 85f;

    private PooledObject pooledObject;
    private float elapsed;
    private bool isPlayingSequence;

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();
    }

    private void Start()
    {
        if (!isPlayingSequence)
        {
            PlaySequence();
        }
    }

    private void Update()
    {
        if (!isPlayingSequence) return;

        elapsed += Time.deltaTime;

        if (impactLinesRenderer != null && impactLinesRenderer.enabled && elapsed >= impactLinesDuration)
        {
            impactLinesRenderer.enabled = false;
        }

        if (elapsed >= recycleDuration)
        {
            ReturnToPoolOrDestroy();
        }
    }

    /// <summary>
    /// Replays the impact lines, dust emitters, and rock fling burst on pool spawn.
    /// </summary>
    public void OnSpawnFromPool()
    {
        if (pooledObject == null) pooledObject = GetComponent<PooledObject>();
        PlaySequence();
    }

    /// <summary>
    /// Stops and clears child particle emitters cleanly when returned to the pool.
    /// </summary>
    public void OnReturnToPool()
    {
        isPlayingSequence = false;
        elapsed = 0f;

        if (impactLinesRenderer != null)
        {
            impactLinesRenderer.enabled = false;
        }

        StopAndClearParticles(dustBackParticles);
        StopAndClearParticles(dustFrontParticles);
    }

    private void PlaySequence()
    {
        isPlayingSequence = true;
        elapsed = 0f;

        if (impactLinesRenderer != null)
        {
            impactLinesRenderer.enabled = true;
        }

        if (impactLinesAnimator != null)
        {
            AnimatorResetUtility.TryRebindAndEvaluate(impactLinesAnimator);
        }

        AnimatorResetUtility.TryResetAndPlay(dustBackParticles);
        AnimatorResetUtility.TryResetAndPlay(dustFrontParticles);

        FlingRockBurst(leftAngleMin, leftAngleMax);
        FlingRockBurst(rightAngleMin, rightAngleMax);
    }

    private void FlingRockBurst(float minAngleDeg, float maxAngleDeg)
    {
        if (rockDebrisPrefab == null) return;

        int count = Random.Range(rockCountMinPerSide, rockCountMaxPerSide + 1);
        Vector3 spawnPos = transform.position + rockSpawnOffset;

        for (int i = 0; i < count; i++)
        {
            GameObject rockObj = PoolManager.HasInstance
                ? PoolManager.Instance.Spawn(rockDebrisPrefab, spawnPos, Quaternion.identity)
                : Instantiate(rockDebrisPrefab, spawnPos, Quaternion.identity);

            if (rockObj == null) continue;

            float speed = Random.Range(rockSpeedMin, rockSpeedMax);
            float angleRad = Random.Range(minAngleDeg, maxAngleDeg) * Mathf.Deg2Rad;
            Vector2 velocity = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad)) * speed;

            HardLandRockDebris debris = rockObj.GetComponent<HardLandRockDebris>();
            debris?.Launch(velocity);
        }
    }

    private static void StopAndClearParticles(ParticleSystem ps)
    {
        if (ps != null)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void ReturnToPoolOrDestroy()
    {
        isPlayingSequence = false;
        if (pooledObject != null && PoolManager.HasInstance)
        {
            pooledObject.ReturnToPool();
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
