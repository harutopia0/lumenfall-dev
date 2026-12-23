using UnityEngine;

/// <summary>
/// Deals contact damage to the player via zero-allocation collider overlap
/// while keeping Layer 7 (Player) and Layer 8 (Enemy) physically non-solid to each other.
/// </summary>
[RequireComponent(typeof(Collider2D), typeof(Enemy_Health))]
public class Enemy_ContactDamage : MonoBehaviour
{
    [Header("Contact Damage")]
    [Tooltip("Health masks deducted when the player touches this enemy.")]
    [SerializeField] private float contactDamage = 1f;

    [Tooltip("Layer mask identifying the player collider.")]
    [SerializeField] private LayerMask whatIsPlayer;

    /// <summary>Gets the contact damage in masks dealt to the player.</summary>
    public float ContactDamage => contactDamage;

    /// <summary>Updates the contact damage value at runtime or during prefab setup.</summary>
    public void SetContactDamage(float damage) => contactDamage = Mathf.Max(0f, damage);

    private readonly Collider2D[] overlapBuffer = new Collider2D[2];
    private Collider2D bodyCollider;
    private Enemy_Health health;
    private ContactFilter2D playerFilter;

    private void Awake()
    {
        bodyCollider = GetComponent<Collider2D>();
        health = GetComponent<Enemy_Health>();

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

    private void FixedUpdate()
    {
        if (!CanDealContactDamage()) return;

        int hitCount = Physics2D.OverlapCollider(bodyCollider, playerFilter, overlapBuffer);
        for (int i = 0; i < hitCount; i++)
        {
            if (TryApplyContactDamage(overlapBuffer[i])) return;
        }
    }

    private bool CanDealContactDamage()
    {
        return enabled && health != null && !health.IsDead && bodyCollider != null && bodyCollider.enabled;
    }

    private bool TryApplyContactDamage(Collider2D hit)
    {
        if (hit == null) return false;

        IDamageable damageable = hit.GetComponent<IDamageable>();
        if (damageable == null) return false;
        if (damageable is Entity_Health targetHealth && targetHealth.IsDead) return false;

        Player targetPlayer = hit.GetComponent<Player>() ?? hit.GetComponentInParent<Player>();
        if (targetPlayer != null && targetPlayer.IsAstralSurging)
        {
            targetPlayer.astralSurgeState.TryDamageEnemyBeforeContact(bodyCollider);
            if (health == null || health.IsDead) return false;
        }

        damageable.TakeDamage(contactDamage, transform);
        return true;
    }
}
