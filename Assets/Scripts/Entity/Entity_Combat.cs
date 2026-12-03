using UnityEngine;

/// <summary>
/// Handles directional melee hitboxes, target damage, pogo bouncing, hit recoil, and SOUL generation on hit.
/// </summary>
public class Entity_Combat : MonoBehaviour
{
    private Entity entity;

    /// <summary>
    /// Directional orientations supported for melee nail attacks.
    /// </summary>
    public enum AttackDirection
    {
        Side,
        Up,
        Down
    }

    /// <summary>Damage inflicted per melee hit against matching targets.</summary>
    public float damage = 5f;

    /// <summary>Active melee strike direction used when evaluating hitboxes.</summary>
    [Header("Attack Directions Setup")]
    public AttackDirection currentAttackDir = AttackDirection.Side;
    [SerializeField] private Transform targetCheckSide;
    [SerializeField] private Vector2 boxSizeSide;
    [SerializeField] private Transform targetCheckUp;
    [SerializeField] private Vector2 boxSizeUp;
    [SerializeField] private Transform targetCheckDown;
    [SerializeField] private Vector2 boxSizeDown;

    [Header("Pogo Mechanics")]
    [SerializeField] private float pogoBounceForce = 13f;

    [Header("Target detection")]
    [SerializeField] private LayerMask whatIsTarget;
    [SerializeField] private LayerMask whatIsPogoable;

    [Header("Recoil on Hit")]
    [SerializeField] private Vector2 recoilPower = new Vector2(8.25f, 0f);
    [SerializeField] private float recoilDuration = 0.1f;

    private void Awake()
    {
        entity = GetComponent<Entity>();
    }

    /// <summary>
    /// Evaluates the directional overlap box, deals damage to <see cref="IDamageable"/> targets, and applies recoil, pogo bounce, and SOUL gain.
    /// </summary>
    public void PerformAttack()
    {
        Transform checkPoint = GetCurrentCheckTransform();
        Vector2 boxSize = GetCurrentBoxSize();

        Collider2D[] targets = Physics2D.OverlapBoxAll(checkPoint.position, boxSize, 0f, whatIsTarget);
        bool hitLivingTarget = DamageLivingTargets(targets);

        if (hitLivingTarget)
        {
            ApplyHitFeedback();
        }
        else if (currentAttackDir == AttackDirection.Down && whatIsPogoable != 0)
        {
            if (Physics2D.OverlapBox(checkPoint.position, boxSize, 0f, whatIsPogoable) != null)
            {
                ApplyPogo();
            }
        }
    }

    private bool DamageLivingTargets(Collider2D[] targets)
    {
        bool hitAny = false;

        foreach (Collider2D target in targets)
        {
            if (!TryGetLivingDamageable(target, out IDamageable damageable)) continue;

            hitAny = true;
            damageable.TakeDamage(damage, transform);

            if (entity is Player player && player.soul != null)
            {
                player.soul.GainSoul(player.soul.SoulPerHit);
            }
        }

        return hitAny;
    }

    private void ApplyHitFeedback()
    {
        if (currentAttackDir == AttackDirection.Side)
        {
            ApplyRecoil();
        }
        else if (currentAttackDir == AttackDirection.Down)
        {
            ApplyPogo();
        }
    }

    private static bool TryGetLivingDamageable(Collider2D target, out IDamageable damageable)
    {
        damageable = target.GetComponent<IDamageable>();
        if (damageable == null) return false;
        if (damageable is Entity_Health health && health.IsDead) return false;
        return true;
    }

    /// <summary>
    /// Resolves the active hitbox center transform corresponding to <see cref="currentAttackDir"/>.
    /// </summary>
    /// <returns>The directional check transform, or the root transform when unassigned.</returns>
    public Transform GetCurrentCheckTransform()
    {
        switch (currentAttackDir)
        {
            case AttackDirection.Up:
                return targetCheckUp != null ? targetCheckUp : transform;
            case AttackDirection.Down:
                return targetCheckDown != null ? targetCheckDown : transform;
            case AttackDirection.Side:
            default:
                return targetCheckSide != null ? targetCheckSide : transform;
        }
    }

    private Vector2 GetCurrentBoxSize()
    {
        switch (currentAttackDir)
        {
            case AttackDirection.Up:
                return boxSizeUp;
            case AttackDirection.Down:
                return boxSizeDown;
            case AttackDirection.Side:
            default:
                return boxSizeSide;
        }
    }

    private void ApplyPogo()
    {
        entity.rb.linearVelocity = new Vector2(entity.rb.linearVelocity.x, pogoBounceForce);

        if (entity is Player player)
        {
            player.canAirDash = true;
            player.canDoubleJump = true;
        }
    }

    private void ApplyRecoil()
    {
        if (recoilPower == Vector2.zero || entity == null) return;
        Vector2 recoil = new Vector2(-entity.facingDir * recoilPower.x, recoilPower.y);
        entity.ReceiveKnockback(recoil, recoilDuration);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        if (targetCheckSide != null) Gizmos.DrawWireCube(targetCheckSide.position, boxSizeSide);

        Gizmos.color = Color.cyan;
        if (targetCheckUp != null) Gizmos.DrawWireCube(targetCheckUp.position, boxSizeUp);

        Gizmos.color = Color.yellow;
        if (targetCheckDown != null) Gizmos.DrawWireCube(targetCheckDown.position, boxSizeDown);
    }
}
