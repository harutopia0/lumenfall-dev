using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Handles Starfall Slam and Abyssal Cataclysm ground impact area damage, breakable floor shattering, and hitbox windowing.
/// </summary>
[RequireComponent(typeof(BoxCollider2D), typeof(PooledObject))]
public class Starfall_Shockwave : MonoBehaviour, IPoolable
{
    [Header("Damage Settings")]
    [SerializeField] private float damage = 20f;
    [SerializeField] private Player_Abilities.SpellTier spellTier = Player_Abilities.SpellTier.Base;
    [SerializeField] private bool activateHitboxOnSpawn = true;
    [SerializeField] private LayerMask whatIsTarget;
    [SerializeField] private LayerMask whatIsBreakable;
    [SerializeField] private Vector2 shockwaveBoxSize = new Vector2(8f, 2.2f);
    [SerializeField] private Vector2 shockwaveBoxOffset = new Vector2(0f, 1f);

    [Header("Feedback VFX")]
    [SerializeField] private GameObject hitImpactPrefab;

    private readonly HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();
    private readonly HashSet<Collider2D> hitBreakables = new HashSet<Collider2D>();
    private readonly Collider2D[] overlapBuffer = new Collider2D[16];
    private BoxCollider2D shockwaveCollider;
    private Animator[] childAnimators;
    private bool hasTriggeredThisSpawn;
    private bool hitboxActive;

    public float Damage => damage;

    private void Awake()
    {
        shockwaveCollider = GetComponent<BoxCollider2D>();
        childAnimators = GetComponentsInChildren<Animator>(true);
        SyncColliderBounds();
    }

    private void OnValidate()
    {
        SyncColliderBounds();
    }

    private void SyncColliderBounds()
    {
        if (shockwaveCollider == null)
        {
            shockwaveCollider = GetComponent<BoxCollider2D>();
        }

        if (shockwaveCollider != null)
        {
            shockwaveCollider.size = shockwaveBoxSize;
            shockwaveCollider.offset = shockwaveBoxOffset;
        }
    }

    private void Start()
    {
        if (!hasTriggeredThisSpawn)
        {
            if (activateHitboxOnSpawn)
            {
                EnableHitbox();
            }
            else
            {
                SetHitboxActive(false);
                hasTriggeredThisSpawn = true;
            }
        }
    }

    /// <summary>
    /// Enables the shockwave trigger hitbox and evaluates immediate overlap targets.
    /// </summary>
    public void EnableHitbox()
    {
        SetHitboxActive(true);
        HitTargetsInArea();
    }

    /// <summary>
    /// Evaluates immediate area damage and breakable-floor impacts within the shockwave bounds.
    /// </summary>
    public void HitTargetsInArea()
    {
        hasTriggeredThisSpawn = true;
        Vector2 center = (Vector2)transform.position + shockwaveBoxOffset;

        if (whatIsTarget != 0)
        {
            ContactFilter2D targetFilter = new ContactFilter2D
            {
                useTriggers = Physics2D.queriesHitTriggers,
                useLayerMask = true
            };
            targetFilter.SetLayerMask(whatIsTarget);

            int targetCount = Physics2D.OverlapBox(center, shockwaveBoxSize, 0f, targetFilter, overlapBuffer);
            for (int i = 0; i < targetCount; i++)
            {
                if (overlapBuffer[i] != null)
                {
                    ProcessHit(overlapBuffer[i]);
                }
            }
        }

        if (whatIsBreakable != 0)
        {
            ContactFilter2D breakableFilter = new ContactFilter2D
            {
                useTriggers = Physics2D.queriesHitTriggers,
                useLayerMask = true
            };
            breakableFilter.SetLayerMask(whatIsBreakable);

            int breakableCount = Physics2D.OverlapBox(center, shockwaveBoxSize, 0f, breakableFilter, overlapBuffer);
            for (int i = 0; i < breakableCount; i++)
            {
                Collider2D col = overlapBuffer[i];
                if (col != null && hitBreakables.Add(col))
                {
                    IBreakable b = col.GetComponentInParent<IBreakable>();
                    b?.TryHit(new BreakHitInfo(
                        BreakAttackSource.StarfallShockwave,
                        spellTier,
                        damage,
                        col.bounds.center,
                        Vector2.down,
                        gameObject));
                }
            }
        }
    }

    /// <summary>
    /// Disables the shockwave trigger collider when the shockwave animation passes its impact cutoff frame.
    /// </summary>
    public void DisableHitbox() => SetHitboxActive(false);

    private void SetHitboxActive(bool active)
    {
        hitboxActive = active;
        if (shockwaveCollider != null)
        {
            shockwaveCollider.enabled = active;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!hitboxActive) return;
        ProcessHit(collision);
    }

    private void ProcessHit(Collider2D collision)
    {
        if (((1 << collision.gameObject.layer) & whatIsTarget) == 0) return;

        IDamageable damageable = collision.GetComponent<IDamageable>();
        if (damageable == null || (damageable is Entity_Health health && health.IsDead)) return;
        if (!hitTargets.Add(damageable)) return;

        if (damageable is Enemy_Health enemyHealth)
        {
            enemyHealth.TakeDamage(damage, transform, ignoreEvasion: true);
        }
        else
        {
            damageable.TakeDamage(damage, transform);
        }

        if (hitImpactPrefab != null)
        {
            if (PoolManager.HasInstance)
            {
                PoolManager.Instance.Spawn(hitImpactPrefab, collision.bounds.center, Quaternion.identity);
            }
            else
            {
                Instantiate(hitImpactPrefab, collision.bounds.center, Quaternion.identity);
            }
        }
    }

    /// <summary>
    /// Resets per-spawn hit tracking, rebinds child animators, and activates hitbox when configured.
    /// </summary>
    public void OnSpawnFromPool()
    {
        hitTargets.Clear();
        hitBreakables.Clear();
        hasTriggeredThisSpawn = false;

        if (childAnimators != null)
        {
            for (int i = 0; i < childAnimators.Length; i++)
            {
                AnimatorResetUtility.TryRebindAndEvaluate(childAnimators[i]);
            }
        }

        if (activateHitboxOnSpawn)
        {
            EnableHitbox();
        }
        else
        {
            SetHitboxActive(false);
            hasTriggeredThisSpawn = true;
        }
    }

    /// <summary>
    /// Clears hit tracking and disables the trigger collider before returning to the pool.
    /// </summary>
    public void OnReturnToPool()
    {
        hitTargets.Clear();
        hitBreakables.Clear();
        DisableHitbox();
        hasTriggeredThisSpawn = false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireCube((Vector2)transform.position + shockwaveBoxOffset, shockwaveBoxSize);
    }
}
