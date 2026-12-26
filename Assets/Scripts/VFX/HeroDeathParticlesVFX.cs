using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Coordinates the pooled <c>Knight_0.prefab -&gt; Hero Death</c> emitters and shockwave clips:
/// <c>Particle Wave</c>, <c>Shade Particles</c>, <c>Death Crack</c> (<c>death_crack_new</c>),
/// and <c>Hit Crack</c> (<c>hit_crack_simple</c>).
/// </summary>
[RequireComponent(typeof(PooledObject))]
public class HeroDeathParticlesVFX : MonoBehaviour, IPoolable
{
    private const float HitCrackHideTime = 0.16f;
    private const float DeathCrackHideTime = 0.35f;

    [SerializeField] private ParticleSystem particleWave;
    [SerializeField] private ParticleSystem shadeParticles;
    [SerializeField] private Animator deathShockwaveAnimator;
    [SerializeField] private SpriteRenderer deathShockwaveRenderer;
    [SerializeField] private Animator hitCrackAnimator;
    [SerializeField] private SpriteRenderer hitCrackRenderer;
    [SerializeField] private GameObject permaDeathLoopingEffects;
    [SerializeField] private ParticleSystem permaBlackBurst;

    private PooledObject pooledObject;
    private float despawnTimer;
    private float elapsed;
    private bool activeSequence;
    private bool hitCrackHidden;
    private bool deathCrackHidden;

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();
    }

    public void BeginDeathSequence(float totalLifetime = 3.5f)
    {
        StopAndClearAll();
        elapsed = 0f;
        despawnTimer = totalLifetime;
        activeSequence = true;
        hitCrackHidden = false;
        deathCrackHidden = false;

        if (particleWave != null) particleWave.Play(true);
        if (shadeParticles != null) shadeParticles.Play(true);

        if (deathShockwaveRenderer != null)
        {
            deathShockwaveRenderer.enabled = true;
            deathShockwaveRenderer.color = Color.white;
            GameObject dcGo = deathShockwaveRenderer.gameObject;
            dcGo.SetActive(false);
            dcGo.SetActive(true);
        }

        if (hitCrackRenderer != null)
        {
            hitCrackRenderer.enabled = true;
            hitCrackRenderer.color = Color.white;
            hitCrackRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-15f, 15f));
            GameObject hcGo = hitCrackRenderer.gameObject;
            hcGo.SetActive(false);
            hcGo.SetActive(true);
        }
    }

    private void Update()
    {
        if (!activeSequence) return;

        float dt = Time.deltaTime;
        elapsed += dt;

        if (!hitCrackHidden && elapsed >= HitCrackHideTime)
        {
            hitCrackHidden = true;
            if (hitCrackRenderer != null) hitCrackRenderer.gameObject.SetActive(false);
        }

        if (!deathCrackHidden && elapsed >= DeathCrackHideTime)
        {
            deathCrackHidden = true;
            if (deathShockwaveRenderer != null) deathShockwaveRenderer.gameObject.SetActive(false);
        }

        despawnTimer -= dt;
        if (despawnTimer <= 0f)
        {
            activeSequence = false;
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

    public void StartPermaDeathLoopingEffects()
    {
        if (permaDeathLoopingEffects != null)
        {
            permaDeathLoopingEffects.SetActive(false);
            permaDeathLoopingEffects.SetActive(true);
        }

        if (permaBlackBurst != null)
        {
            permaBlackBurst.Play(true);
        }
    }

    public void StopPermaDeathLoopingEffects()
    {
        if (permaDeathLoopingEffects != null)
        {
            permaDeathLoopingEffects.SetActive(false);
        }

        if (permaBlackBurst != null)
        {
            permaBlackBurst.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    private void StopAndClearAll()
    {
        if (particleWave != null) particleWave.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (shadeParticles != null) shadeParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (deathShockwaveRenderer != null) deathShockwaveRenderer.gameObject.SetActive(false);
        if (hitCrackRenderer != null) hitCrackRenderer.gameObject.SetActive(false);
        if (permaDeathLoopingEffects != null) permaDeathLoopingEffects.SetActive(false);
        if (permaBlackBurst != null) permaBlackBurst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    public void OnSpawnFromPool()
    {
        activeSequence = false;
        hitCrackHidden = false;
        deathCrackHidden = false;
        elapsed = 0f;
        despawnTimer = 3.5f;
        StopAndClearAll();
    }

    public void OnReturnToPool()
    {
        activeSequence = false;
        hitCrackHidden = false;
        deathCrackHidden = false;
        elapsed = 0f;
        despawnTimer = 0f;
        StopAndClearAll();
    }
}
