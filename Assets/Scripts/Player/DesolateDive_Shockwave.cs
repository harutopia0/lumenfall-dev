using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;

[RequireComponent(typeof(PooledObject))]
public class DesolateDive_Shockwave : MonoBehaviour, IPoolable
{
    [Header("Damage Settings")]
    [SerializeField] private float damage = 20f;
    [SerializeField] private LayerMask whatIsTarget;
    [SerializeField] private LayerMask whatIsBreakable;
    [SerializeField] private Vector2 shockwaveBoxSize = new Vector2(4.5f, 2.5f);
    [SerializeField] private Vector2 shockwaveBoxOffset = new Vector2(0f, 0.5f);

    [Header("Feedback VFX")]
    [SerializeField] private GameObject hitImpactPrefab;

    private readonly HashSet<Collider2D> hitTargets = new HashSet<Collider2D>();
    private readonly HashSet<Collider2D> hitBreakables = new HashSet<Collider2D>();
    private bool hasTriggeredThisSpawn;

    private void Start()
    {
        if (!hasTriggeredThisSpawn)
        {
            HitTargetsInArea();
        }
    }

    public void HitTargetsInArea()
    {
        hasTriggeredThisSpawn = true;
        Vector2 center = (Vector2)transform.position + shockwaveBoxOffset;

        if (whatIsTarget != 0)
        {
            Collider2D[] targets = Physics2D.OverlapBoxAll(center, shockwaveBoxSize, 0f, whatIsTarget);
            foreach (var col in targets)
            {
                ProcessHit(col);
            }
        }

        if (whatIsBreakable != 0)
        {
            Collider2D[] breakables = Physics2D.OverlapBoxAll(center, shockwaveBoxSize, 0f, whatIsBreakable);
            foreach (var col in breakables)
            {
                if (hitBreakables.Add(col))
                {
                    IBreakable b = col.GetComponent<IBreakable>();
                    b?.Break(col.bounds.center, Vector2.down);
                }
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision) => ProcessHit(collision);

    private void ProcessHit(Collider2D collision)
    {
        if (((1 << collision.gameObject.layer) & whatIsTarget) == 0) return;
        if (!hitTargets.Add(collision)) return;

        IDamageable damageable = collision.GetComponent<IDamageable>();
        if (damageable != null)
        {
            damageable.TakeDamage(damage, transform);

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
        hitTargets.Clear();
        hitBreakables.Clear();
        HitTargetsInArea();
    }

    public void OnReturnToPool()
    {
        hitTargets.Clear();
        hitBreakables.Clear();
        hasTriggeredThisSpawn = false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireCube((Vector2)transform.position + shockwaveBoxOffset, shockwaveBoxSize);
    }
}
