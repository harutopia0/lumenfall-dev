using UnityEngine;

/// <summary>
/// Deals Hollow Knight-style contact damage to the player via zero-allocation collider overlap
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
        if (!enabled || health.IsDead || bodyCollider == null || !bodyCollider.enabled) return;

        int hitCount = Physics2D.OverlapCollider(bodyCollider, playerFilter, overlapBuffer);
        for (int i = 0; i < hitCount; i++)
        {
            Collider2D hit = overlapBuffer[i];
            if (hit == null) continue;

            Player_Health playerHealth = hit.GetComponent<Player_Health>();
            if (playerHealth != null && !playerHealth.IsDead && !playerHealth.IsInvincible)
            {
                playerHealth.TakeDamage(contactDamage, transform);
                return;
            }
        }
    }
}
