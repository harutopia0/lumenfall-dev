using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Pooled vertical flame column hazard spawned by Bloomflame Dread beneath the player
/// (export_alt <c>Grimm_flare_pillar</c>: Telegraph -> Erupt Column -> AfterBurn Circle -> Pool Return).
/// </summary>
[RequireComponent(typeof(PooledObject), typeof(BoxCollider2D))]
public class EnemyFlamePillar : MonoBehaviour, IPoolable
{
    [Header("Timing & Damage")]
    [SerializeField] private float telegraphDuration = 0.50f;
    [SerializeField] private float activeDuration = 0.25f;
    [SerializeField] private float fadeDuration = 0.25f;
    [SerializeField] private float afterBurnDuration = 1.0f;
    [SerializeField] private float burnEndDuration = 0.25f;
    [SerializeField] private float afterBurnRadius = 1.64f;
    [SerializeField] private float damage = 2f;
    [SerializeField] private LayerMask whatIsPlayer;

    [Header("Visuals & Audio")]
    [SerializeField] private ParticleSystem flameBlastParticles;
    [SerializeField] private ParticleSystem flameBlastParticlesSecondary;
    [SerializeField] private ParticleSystem afterBurnParticles;
    [SerializeField] private SoundCue eruptCue;

    public bool IsPillarSpriteVisible => spriteRenderer != null && spriteRenderer.enabled;
    public bool IsAfterBurnActive => phase == 2;

    private readonly HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();
    private readonly Collider2D[] overlapBuffer = new Collider2D[4];
    private BoxCollider2D hitbox;
    private SpriteRenderer spriteRenderer;
    private Animator anim;
    private PooledObject pooledObject;
    private ContactFilter2D playerFilter;

    private float timer;
    private int phase; // 0 = telegraph, 1 = erupt column, 2 = afterburn, 3 = burn end
    private bool isReleased;

    private void Awake()
    {
        hitbox = GetComponent<BoxCollider2D>();
        hitbox.isTrigger = true;
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        anim = GetComponentInChildren<Animator>();
        pooledObject = GetComponent<PooledObject>();

        if (whatIsPlayer == 0)
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0) whatIsPlayer = 1 << playerLayer;
        }

        playerFilter = new ContactFilter2D
        {
            useLayerMask = true,
            layerMask = whatIsPlayer,
            useTriggers = true
        };
    }

    /// <summary>
    /// Configures damage and telegraph/active timings right after spawning from <see cref="PoolManager"/>.
    /// </summary>
    public void Initialize(float pillarDamage = 2f, float telegraph = -1f, float active = -1f)
    {
        damage = pillarDamage;
        if (telegraph > 0f) telegraphDuration = telegraph;
        if (active > 0f) activeDuration = active;
        BeginTelegraph();
    }

    private void BeginTelegraph()
    {
        isReleased = false;
        phase = 0;
        timer = telegraphDuration;
        hitTargets.Clear();
        if (hitbox != null) hitbox.enabled = false;
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
        }
        SetFlameBlastActive(false, clear: true);
        if (afterBurnParticles != null)
        {
            afterBurnParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        if (anim != null)
        {
            anim.enabled = true;
            anim.Rebind();
            anim.Update(0f);
            anim.speed = telegraphDuration > 0.01f ? 0.50f / telegraphDuration : 1f;
            anim.SetBool("erupt", true);
            anim.Play("erupt", 0, 0f);
        }
    }

    private void Update()
    {
        if (isReleased) return;

        if (phase == 2 && spriteRenderer != null && spriteRenderer.enabled && anim != null && !anim.IsInTransition(0))
        {
            AnimatorStateInfo st = anim.GetCurrentAnimatorStateInfo(0);
            if (!st.loop && st.normalizedTime >= 1f)
            {
                spriteRenderer.enabled = false;
                anim.enabled = false;
            }
        }

        timer -= Time.deltaTime;
        if (phase == 0 && timer <= 0f)
        {
            EnterActivePhase();
        }
        else if (phase == 1 && timer <= 0f)
        {
            EnterAfterBurnPhase();
        }
        else if (phase == 2 && timer <= 0f)
        {
            EnterBurnEndPhase();
        }
        else if (phase == 3 && timer <= 0f)
        {
            Release();
        }
    }

    private void FixedUpdate()
    {
        if (isReleased) return;

        if (phase == 1 && hitbox != null && hitbox.enabled)
        {
            int count = Physics2D.OverlapCollider(hitbox, playerFilter, overlapBuffer);
            ApplyHits(count);
        }
        else if (phase == 2)
        {
            Vector2 center = new Vector2(transform.position.x, transform.position.y + 0.2f);
            int count = Physics2D.OverlapCircle(center, afterBurnRadius, playerFilter, overlapBuffer);
            ApplyHits(count);
        }
    }

    private void ApplyHits(int count)
    {
        for (int i = 0; i < count; i++)
        {
            Collider2D col = overlapBuffer[i];
            if (col == null) continue;
            IDamageable target = col.GetComponent<IDamageable>() ?? col.GetComponentInParent<IDamageable>();
            if (target == null || hitTargets.Contains(target)) continue;
            if (target is Entity_Health h && h.IsDead) continue;

            hitTargets.Add(target);
            target.TakeDamage(damage, transform);
        }
    }

    private void EnterActivePhase()
    {
        phase = 1;
        timer = activeDuration;
        if (hitbox != null) hitbox.enabled = true;
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
        }
        if (anim != null)
        {
            anim.enabled = true;
            anim.speed = 1f;
            anim.SetBool("erupt", true);
            anim.Play("erupt", 0, 0.50f);
        }
        SetFlameBlastActive(true, clear: true);
        if (eruptCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(eruptCue, transform.position);
        }
        EventBus.Publish(new CameraShakeEvent(0.25f));
    }

    private void EnterAfterBurnPhase()
    {
        phase = 2;
        timer = afterBurnDuration;
        if (hitbox != null) hitbox.enabled = false;
        SetFlameBlastActive(false, clear: false);
        if (fadeDuration <= 0f)
        {
            if (spriteRenderer != null) spriteRenderer.enabled = false;
            if (anim != null) anim.enabled = false;
        }
        if (afterBurnParticles != null)
        {
            afterBurnParticles.Clear();
            afterBurnParticles.Play();
        }
    }

    private void EnterBurnEndPhase()
    {
        phase = 3;
        timer = burnEndDuration;
        if (hitbox != null) hitbox.enabled = false;
        if (spriteRenderer != null) spriteRenderer.enabled = false;
        if (anim != null) anim.enabled = false;
        SetFlameBlastActive(false, clear: true);
        if (afterBurnParticles != null)
        {
            afterBurnParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    private void Release()
    {
        if (isReleased) return;
        isReleased = true;
        if (hitbox != null) hitbox.enabled = false;
        if (spriteRenderer != null) spriteRenderer.enabled = false;
        if (anim != null) anim.enabled = false;
        SetFlameBlastActive(false, clear: true);
        if (afterBurnParticles != null)
        {
            afterBurnParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        if (pooledObject == null) pooledObject = GetComponent<PooledObject>();
        if (pooledObject != null && PoolManager.HasInstance)
        {
            pooledObject.ReturnToPool();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void OnSpawnFromPool()
    {
        BeginTelegraph();
    }

    public void OnReturnToPool()
    {
        isReleased = true;
        phase = 0;
        hitTargets.Clear();
        if (hitbox != null) hitbox.enabled = false;
        if (spriteRenderer != null) spriteRenderer.enabled = false;
        if (anim != null)
        {
            anim.speed = 1f;
            anim.enabled = false;
        }
        SetFlameBlastActive(false, clear: true);
        if (afterBurnParticles != null)
        {
            afterBurnParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void SetFlameBlastActive(bool active, bool clear)
    {
        ParticleSystemStopBehavior stopMode = clear
            ? ParticleSystemStopBehavior.StopEmittingAndClear
            : ParticleSystemStopBehavior.StopEmitting;
        SetParticleState(flameBlastParticles, active, stopMode);
        SetParticleState(flameBlastParticlesSecondary, active, stopMode);
    }

    private static void SetParticleState(ParticleSystem ps, bool active, ParticleSystemStopBehavior stopMode)
    {
        if (ps == null) return;
        if (active)
        {
            ps.Clear();
            ps.Play();
        }
        else
        {
            ps.Stop(true, stopMode);
        }
    }
}
