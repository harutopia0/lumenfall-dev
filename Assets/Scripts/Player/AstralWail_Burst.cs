using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Multi-hit upward burst hitbox used by Astral Wail (Lv1: 3 * 13 = 39) and Void Tempest (Lv2: 4 * 20 = 80).
/// </summary>
[RequireComponent(typeof(PooledObject))]
public class AstralWail_Burst : MonoBehaviour, IPoolable
{
    [Header("Damage Settings")]
    [SerializeField] private float damagePerHit = 13f;
    [SerializeField] private Player_Abilities.SpellTier spellTier = Player_Abilities.SpellTier.Base;
    [SerializeField] private int maxHitsPerTarget = 3;
    [SerializeField] private float hitInterval = 0.11f;
    [SerializeField] private float activeStartDelay = 0.05f;
    [SerializeField] private float activeEndTime = 0.45f;
    [SerializeField] private LayerMask whatIsTarget;
    [SerializeField] private LayerMask whatIsBreakable = 1 << 12;

    [Header("Feedback VFX")]
    [SerializeField] private GameObject hitImpactPrefab;

    private class TargetHitRecord
    {
        public int hitsCount;
        public float lastHitTime;
    }

    private readonly Dictionary<IDamageable, TargetHitRecord> hitRecords = new Dictionary<IDamageable, TargetHitRecord>();
    private readonly HashSet<IBreakable> hitBreakables = new HashSet<IBreakable>();
    private readonly Collider2D[] overlapBuffer = new Collider2D[16];
    private Collider2D burstCollider;
    private Animator[] childAnimators;
    private float elapsedSinceSpawn;
    private bool hitboxActive;
    private bool eventDrivenThisSpawn;

    public float DamagePerHit => damagePerHit;
    public int MaxHitsPerTarget => maxHitsPerTarget;

    private void Awake()
    {
        burstCollider = GetComponent<Collider2D>();
        childAnimators = GetComponentsInChildren<Animator>(true);
    }

    private void Update()
    {
        elapsedSinceSpawn += Time.deltaTime;
        if (!eventDrivenThisSpawn)
        {
            if (!hitboxActive && elapsedSinceSpawn >= activeStartDelay && elapsedSinceSpawn < activeEndTime)
            {
                SetHitboxActive(true);
                EvaluateImmediateOverlaps();
                return;
            }
            else if (hitboxActive && elapsedSinceSpawn >= activeEndTime)
            {
                SetHitboxActive(false);
                return;
            }
        }

        if (hitboxActive)
        {
            EvaluateImmediateOverlaps();
        }
    }

    /// <summary>
    /// Animation event fired at Frame 1 (0.05s @ 20 FPS) to enable the burst hitbox.
    /// </summary>
    public void OnBurstHitboxStart()
    {
        eventDrivenThisSpawn = true;
        SetHitboxActive(true);
        EvaluateImmediateOverlaps();
    }

    /// <summary>
    /// Animation event fired at Frame 9 (0.45s @ 20 FPS) to disable the burst hitbox.
    /// </summary>
    public void OnBurstHitboxEnd()
    {
        eventDrivenThisSpawn = true;
        SetHitboxActive(false);
    }

    private void SetHitboxActive(bool active)
    {
        hitboxActive = active;
        if (burstCollider != null)
        {
            burstCollider.enabled = active;
        }
    }

    private void EvaluateImmediateOverlaps()
    {
        if (burstCollider == null || !hitboxActive) return;

        LayerMask combinedMask = whatIsTarget | whatIsBreakable;
        if (combinedMask == 0) return;

        ContactFilter2D filter = new ContactFilter2D
        {
            useTriggers = Physics2D.queriesHitTriggers,
            useLayerMask = true
        };
        filter.SetLayerMask(combinedMask);

        int count = Physics2D.OverlapCollider(burstCollider, filter, overlapBuffer);
        for (int i = 0; i < count; i++)
        {
            if (overlapBuffer[i] != null)
            {
                ProcessHit(overlapBuffer[i]);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (hitboxActive) ProcessHit(collision);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (hitboxActive) ProcessHit(collision);
    }

    private void ProcessHit(Collider2D collision)
    {
        if (whatIsBreakable != 0 && ((1 << collision.gameObject.layer) & whatIsBreakable) != 0)
        {
            IBreakable breakable = collision.GetComponentInParent<IBreakable>();
            if (breakable != null && hitBreakables.Add(breakable))
            {
                breakable.TryHit(new BreakHitInfo(
                    BreakAttackSource.AstralWail,
                    spellTier,
                    damagePerHit,
                    collision.bounds.center,
                    Vector2.up,
                    gameObject));
            }
        }

        if (((1 << collision.gameObject.layer) & whatIsTarget) == 0) return;

        IDamageable damageable = collision.GetComponent<IDamageable>();
        if (damageable == null || (damageable is Entity_Health health && health.IsDead)) return;

        float currentTime = Time.time;
        if (!hitRecords.TryGetValue(damageable, out TargetHitRecord record))
        {
            record = new TargetHitRecord { hitsCount = 0, lastHitTime = -999f };
            hitRecords[damageable] = record;
        }

        if (record.hitsCount >= maxHitsPerTarget) return;

        if (currentTime >= record.lastHitTime + hitInterval)
        {
            record.hitsCount++;
            record.lastHitTime = currentTime;

            if (damageable is Enemy_Health enemyHealth)
            {
                enemyHealth.TakeDamage(damagePerHit, transform, ignoreEvasion: true);
            }
            else
            {
                damageable.TakeDamage(damagePerHit, transform);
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
    }

    public void OnSpawnFromPool()
    {
        hitRecords.Clear();
        hitBreakables.Clear();
        elapsedSinceSpawn = 0f;
        eventDrivenThisSpawn = false;
        SetHitboxActive(activeStartDelay <= 0f);

        if (childAnimators != null)
        {
            for (int i = 0; i < childAnimators.Length; i++)
            {
                AnimatorResetUtility.TryRebindAndEvaluate(childAnimators[i]);
            }
        }

        if (hitboxActive)
        {
            EvaluateImmediateOverlaps();
        }
    }

    public void OnReturnToPool()
    {
        hitRecords.Clear();
        hitBreakables.Clear();
        elapsedSinceSpawn = 0f;
        eventDrivenThisSpawn = false;
        SetHitboxActive(false);
    }
}
