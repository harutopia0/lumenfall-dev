using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;

[RequireComponent(typeof(PooledObject))]
public class HowlingWraiths_Burst : MonoBehaviour, IPoolable
{
    [Header("Damage Settings")]
    [SerializeField] private float damagePerHit = 15f;
    [SerializeField] private int maxHitsPerTarget = 3;
    [SerializeField] private float hitInterval = 0.12f;
    [SerializeField] private LayerMask whatIsTarget;

    [Header("Feedback VFX")]
    [SerializeField] private GameObject hitImpactPrefab;

    private class TargetHitRecord
    {
        public int hitsCount;
        public float lastHitTime;
    }

    private readonly Dictionary<Collider2D, TargetHitRecord> hitRecords = new Dictionary<Collider2D, TargetHitRecord>();

    private void OnTriggerEnter2D(Collider2D collision) => ProcessHit(collision);
    private void OnTriggerStay2D(Collider2D collision) => ProcessHit(collision);

    private void ProcessHit(Collider2D collision)
    {
        if (((1 << collision.gameObject.layer) & whatIsTarget) == 0) return;

        float currentTime = Time.time;

        if (!hitRecords.TryGetValue(collision, out TargetHitRecord record))
        {
            record = new TargetHitRecord { hitsCount = 0, lastHitTime = 0f };
            hitRecords[collision] = record;
        }

        if (record.hitsCount >= maxHitsPerTarget) return;

        if (currentTime >= record.lastHitTime + hitInterval)
        {
            IDamageable damageable = collision.GetComponent<IDamageable>();
            if (damageable == null || (damageable is Entity_Health health && health.IsDead)) return;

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
    }

    public void OnReturnToPool()
    {
        hitRecords.Clear();
    }
}
