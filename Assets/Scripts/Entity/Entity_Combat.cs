using UnityEngine;
using Lumenfall.Core;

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

    [Header("Hit Event Config")]
    [Tooltip("Blend factor between closest surface contact point (0) and collider center (1) for hit impact VFX.")]
    [SerializeField] [Range(0f, 1f)] private float hitPointCenterBlend = 0.35f;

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
        bool hitLivingTarget = DamageLivingTargets(targets, checkPoint.position);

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

    private bool DamageLivingTargets(Collider2D[] targets, Vector2 attackOrigin)
    {
        bool hitAny = false;
        Vector2 hitDirection = ResolveAttackDirectionVector();
        GameObject attacker = entity != null ? entity.gameObject : gameObject;

        foreach (Collider2D target in targets)
        {
            if (!TryGetLivingDamageable(target, out IDamageable damageable)) continue;

            hitAny = true;
            damageable.TakeDamage(damage, transform);

            Vector2 closestPoint = target.ClosestPoint(attackOrigin);
            Vector2 hitPoint = Vector2.Lerp(closestPoint, target.bounds.center, hitPointCenterBlend);
            EventBus.Publish(new CombatHitEvent(attacker, target, hitPoint, hitDirection, damage));

            if (entity is Player player && player.soul != null)
            {
                player.soul.GainSoul(player.soul.SoulPerHit);
            }
        }

        return hitAny;
    }

    private Vector2 ResolveAttackDirectionVector()
    {
        switch (currentAttackDir)
        {
            case AttackDirection.Up:
                return Vector2.up;
            case AttackDirection.Down:
                return Vector2.down;
            case AttackDirection.Side:
            default:
                int dir = entity != null ? entity.facingDir : 1;
                return new Vector2(dir, 0f);
        }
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
        float verticalVelocity = Mathf.Approximately(recoilPower.y, 0f) && entity.rb != null
            ? entity.rb.linearVelocity.y
            : recoilPower.y;
        Vector2 recoil = new Vector2(-entity.facingDir * recoilPower.x, verticalVelocity);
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
