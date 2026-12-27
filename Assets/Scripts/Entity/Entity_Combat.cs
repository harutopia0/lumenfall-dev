using System.Collections;
using System.Collections.Generic;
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
    [SerializeField] private float pogoBounceForce = 12f;
    [SerializeField] private float pogoBounceDuration = 0.25f;

    [Header("Target detection")]
    [SerializeField] private LayerMask whatIsTarget;
    [SerializeField] private LayerMask whatIsPogoable;
    [SerializeField] private LayerMask whatIsBreakable;

    [Header("Recoil on Hit")]
    [SerializeField] private Vector2 recoilPower = new Vector2(3.75f, 0f);
    [SerializeField] private float recoilDuration = 0.16f;
    [SerializeField] private int recoilSteps = 8;

    [Header("Hit Event Config")]
    [Tooltip("Blend factor between closest surface contact point (0) and collider center (1) for hit impact VFX.")]
    [SerializeField] [Range(0f, 1f)] private float hitPointCenterBlend = 0.5f;

    [Header("Terrain Thunk & Spike Tink")]
    [SerializeField] private bool enableTerrainThunk = false;
    [SerializeField] private LayerMask whatIsTerrain;
    [SerializeField] private float terrainRecoilSpeed = 3.75f;
    [SerializeField] private float terrainRecoilDuration = 0.16f;
    [SerializeField] private float nailTerrainCheckTime = 0.12f;

    private Collider2D mainCollider;
    private Coroutine terrainCheckCo;
    private readonly Collider2D[] spikeOverlapBuffer = new Collider2D[8];
    private readonly Collider2D[] breakableOverlapBuffer = new Collider2D[8];
    private readonly RaycastHit2D[] terrainCastBuffer = new RaycastHit2D[8];
    private readonly HashSet<Collider2D> hitTargetsThisSwing = new HashSet<Collider2D>();
    private readonly HashSet<IBreakable> hitBreakablesThisSwing = new HashSet<IBreakable>();
    private bool slashWindowActive;
    private bool slashWindowArmed;
    private bool hasEvaluatedThisSwing;
    private bool hasStartedTerrainCheckThisSwing;
    private bool hasAppliedHitFeedbackThisSwing;
    private bool hasHandledTinkThisSwing;
    private bool hasParriedThisSwing;
    private bool hasCustomStrikeSpec;
    private BladeSlashStrikeSpec activeStrikeSpec;

    /// <summary>Gets whether the player's basic nail slash parry window is currently open.</summary>
    public bool IsParryWindowActive => slashWindowActive && !hasParriedThisSwing && entity is Player;

    private void Awake()
    {
        entity = GetComponent<Entity>();
        mainCollider = GetComponent<Collider2D>();
    }

    private void OnDisable()
    {
        if (terrainCheckCo != null)
        {
            StopCoroutine(terrainCheckCo);
            terrainCheckCo = null;
        }
    }

    /// <summary>
    /// Arms a new melee slash swing so subsequent frame events can activate the hitbox window.
    /// </summary>
    public void ArmSlashWindow()
    {
        hasCustomStrikeSpec = false;
        slashWindowArmed = true;
        slashWindowActive = false;
        ResetSwingTracking();
    }

    /// <summary>
    /// Arms a new melee slash swing using a custom <see cref="BladeSlashStrikeSpec"/> payload.
    /// </summary>
    public void ArmSlashWindow(in BladeSlashStrikeSpec spec)
    {
        activeStrikeSpec = spec;
        hasCustomStrikeSpec = true;
        currentAttackDir = spec.AttackDirection;
        slashWindowArmed = true;
        slashWindowActive = false;
        ResetSwingTracking();
    }

    /// <summary>
    /// Opens the melee slash hitbox window when the Slash VFX animation reaches its active arc frame.
    /// </summary>
    public void BeginSlashWindow()
    {
        if (!slashWindowArmed) return;

        slashWindowActive = true;
        ResetSwingTracking();
    }

    /// <summary>
    /// Evaluates the active melee hitbox window inside FixedUpdate while between start and end animation events.
    /// </summary>
    public void TickSlashWindow()
    {
        if (!slashWindowActive) return;

        EvaluateMeleeStrike();
    }

    /// <summary>
    /// Closes the melee slash hitbox window on the VFX end event, ensuring at least one evaluation on low-FPS frames.
    /// </summary>
    public void EndSlashWindow()
    {
        if (slashWindowActive && !hasEvaluatedThisSwing)
        {
            EvaluateMeleeStrike();
        }

        slashWindowActive = false;
        slashWindowArmed = false;
        hasCustomStrikeSpec = false;
        hitTargetsThisSwing.Clear();
        hitBreakablesThisSwing.Clear();
    }

    /// <summary>
    /// Immediately aborts any armed or active melee slash window without evaluating hits (used on state interruption).
    /// </summary>
    public void CancelSlashWindow()
    {
        slashWindowActive = false;
        slashWindowArmed = false;
        hasCustomStrikeSpec = false;
        hitTargetsThisSwing.Clear();
        hitBreakablesThisSwing.Clear();
    }

    /// <summary>
    /// Evaluates a single-frame directional overlap box strike for animation-triggered attacks (e.g., enemies).
    /// </summary>
    public void PerformAttack()
    {
        if (slashWindowActive) return;
        hasCustomStrikeSpec = false;
        ResetSwingTracking();
        EvaluateMeleeStrike();
        hitTargetsThisSwing.Clear();
    }

    private void ResetSwingTracking()
    {
        hitTargetsThisSwing.Clear();
        hitBreakablesThisSwing.Clear();
        hasAppliedHitFeedbackThisSwing = false;
        hasHandledTinkThisSwing = false;
        hasParriedThisSwing = false;
        hasEvaluatedThisSwing = false;
        hasStartedTerrainCheckThisSwing = false;
    }

    private void EvaluateMeleeStrike()
    {
        hasEvaluatedThisSwing = true;
        Vector2 attackOrigin = ResolveActiveAttackOrigin();
        Vector2 boxSize = hasCustomStrikeSpec ? activeStrikeSpec.BoxSize : GetCurrentBoxSize();

        CheckParryClashes(attackOrigin, boxSize);

        Collider2D[] targets = Physics2D.OverlapBoxAll(attackOrigin, boxSize, 0f, whatIsTarget);
        bool hitLivingTarget = DamageLivingTargets(targets, attackOrigin);
        bool hitValidBreakable = DamageBreakableTargets(attackOrigin, boxSize);

        if ((hitLivingTarget || hitValidBreakable) && !hasAppliedHitFeedbackThisSwing)
        {
            hasAppliedHitFeedbackThisSwing = true;
            ApplyHitFeedback();
        }

        if (hitValidBreakable)
        {
            hasHandledTinkThisSwing = true;
        }
        else if (!hitLivingTarget && enableTerrainThunk && !hasHandledTinkThisSwing)
        {
            if (TryHandleSpikeOrBlockTink(attackOrigin, boxSize))
            {
                hasHandledTinkThisSwing = true;
            }
            else if (whatIsTerrain != 0 && !hasStartedTerrainCheckThisSwing)
            {
                hasStartedTerrainCheckThisSwing = true;
                if (terrainCheckCo != null) StopCoroutine(terrainCheckCo);
                AttackDirection thunkDir = hasCustomStrikeSpec ? activeStrikeSpec.AttackDirection : currentAttackDir;
                Vector2? customDir = hasCustomStrikeSpec ? activeStrikeSpec.Direction : (Vector2?)null;
                bool suppressRecoil = hasCustomStrikeSpec && activeStrikeSpec.SuppressTerrainRecoil;
                terrainCheckCo = StartCoroutine(CheckForTerrainThunkCo(thunkDir, customDir, suppressRecoil));
            }
        }
        else if (!hitLivingTarget && currentAttackDir == AttackDirection.Down && whatIsPogoable != 0 && !hasHandledTinkThisSwing)
        {
            if (Physics2D.OverlapBox(attackOrigin, boxSize, 0f, whatIsPogoable) != null)
            {
                hasHandledTinkThisSwing = true;
                ApplyPogo();
            }
        }
    }

    /// <summary>
    /// Checks whether the active player slash box overlaps <paramref name="hitbox"/> and triggers
    /// <c>export_alt</c> <c>nail_clash_tink</c> parry feedback when matched.
    /// </summary>
    public bool TryParryAgainstHitbox(EnemyMeleeHitbox hitbox)
    {
        if (!IsParryWindowActive || hitbox == null || !hitbox.IsParryableActive) return false;
        Collider2D hitboxCol = hitbox.TriggerCollider;
        if (hitboxCol == null) return false;

        Vector2 attackOrigin = ResolveActiveAttackOrigin();
        Vector2 boxSize = hasCustomStrikeSpec ? activeStrikeSpec.BoxSize : GetCurrentBoxSize();
        if (!DoesSlashOverlapCollider(attackOrigin, boxSize, hitboxCol)) return false;

        TriggerNailParry(hitbox);
        return true;
    }

    private void CheckParryClashes(Vector2 attackOrigin, Vector2 boxSize)
    {
        if (!IsParryWindowActive) return;

        var activeList = EnemyMeleeHitbox.ActiveParryableHitboxes;
        for (int i = activeList.Count - 1; i >= 0; i--)
        {
            if (i >= activeList.Count) continue;
            EnemyMeleeHitbox hb = activeList[i];
            if (hb == null || !hb.IsParryableActive) continue;
            Collider2D hbCol = hb.TriggerCollider;
            if (hbCol == null) continue;

            if (DoesSlashOverlapCollider(attackOrigin, boxSize, hbCol))
            {
                TriggerNailParry(hb);
                break;
            }
        }
    }

    private static bool DoesSlashOverlapCollider(Vector2 attackOrigin, Vector2 boxSize, Collider2D col)
    {
        Vector2 half = boxSize * 0.5f;
        Vector2 closest = col.ClosestPoint(attackOrigin);
        return Mathf.Abs(closest.x - attackOrigin.x) <= half.x + 0.001f
            && Mathf.Abs(closest.y - attackOrigin.y) <= half.y + 0.001f;
    }

    private void TriggerNailParry(EnemyMeleeHitbox hitbox)
    {
        if (!(entity is Player player)) return;

        hasParriedThisSwing = true;
        hasHandledTinkThisSwing = true;
        hitbox.NotifyParried();

        player.health?.GrantParryInvulnerability(Player_Health.DefaultParryInvulnDuration);
        EventBus.Publish(new HitStopRequestedEvent(0.25f, 0f, 0.01f, 0.10f));
        EventBus.Publish(new CameraShakeEvent(CameraShakeCue.EnemyKill));

        Vector2 clashDir;
        switch (currentAttackDir)
        {
            case AttackDirection.Down:
                clashDir = Vector2.down;
                ApplyPogo();
                break;
            case AttackDirection.Up:
                clashDir = Vector2.up;
                ApplyRecoilDown();
                break;
            case AttackDirection.Side:
            default:
                Vector2 strikeDir = ResolveAttackDirectionVector();
                int dirX = strikeDir.x >= 0f ? 1 : -1;
                clashDir = new Vector2(dirX, 0f);
                if (recoilPower != Vector2.zero)
                {
                    player.BeginHorizontalRecoil(-dirX, recoilPower.x, recoilSteps);
                }
                break;
        }

        Vector2 clashOrigin = (Vector2)player.transform.position + clashDir * 1.5f;
        EventBus.Publish(new NailParryEvent(player.gameObject, clashOrigin, clashDir, hitbox));
        player.ScheduleNailParryRecover();
    }

    private Vector2 ResolveActiveAttackOrigin()
    {
        if (!hasCustomStrikeSpec)
        {
            Transform defaultAnchor = GetCurrentCheckTransform();
            return defaultAnchor != null ? (Vector2)defaultAnchor.position : (Vector2)transform.position;
        }

        Transform anchor = GetCurrentCheckTransform(activeStrikeSpec.AttackDirection);
        if (anchor == null) return transform.position;

        if (activeStrikeSpec.MirrorHorizontal && anchor.parent != null)
        {
            Vector3 lp = anchor.localPosition;
            return anchor.parent.TransformPoint(new Vector3(-lp.x, lp.y, lp.z));
        }

        return anchor.position;
    }

    private bool DamageLivingTargets(Collider2D[] targets, Vector2 attackOrigin)
    {
        bool hitAny = false;
        Vector2 hitDirection = ResolveAttackDirectionVector();
        GameObject attacker = entity != null ? entity.gameObject : gameObject;

        foreach (Collider2D target in targets)
        {
            if (target == null || !hitTargetsThisSwing.Add(target)) continue;
            if (!TryGetLivingDamageable(target, out IDamageable damageable)) continue;

            if (damageable is Enemy_Health enemyHealth)
            {
                if (!enemyHealth.TakeDamageWithKnockback(damage, transform, ignoreEvasion: false, knockbackMagnitude: 1f))
                {
                    continue;
                }
            }
            else
            {
                damageable.TakeDamage(damage, transform);
            }

            hitAny = true;

            if (damageable is Entity_Health targetHealth && targetHealth.IsDead)
            {
                EventBus.Publish(new HitStopRequestedEvent(0.03f, 0f, 0.04f, 0.04f));
                EventBus.Publish(new CameraShakeEvent(CameraShakeCue.EnemyKill));
            }

            Vector2 closestPoint = target.ClosestPoint(attackOrigin);
            Vector2 hitPoint = Vector2.Lerp(closestPoint, target.bounds.center, hitPointCenterBlend);
            EventBus.Publish(new CombatHitEvent(attacker, target, hitPoint, hitDirection, damage));

            if (entity is Player player && player.lumen != null)
            {
                player.lumen.GainLumen(player.lumen.LumenPerHit);
            }
        }

        return hitAny;
    }

    private bool DamageBreakableTargets(Vector2 attackOrigin, Vector2 boxSize)
    {
        if (whatIsBreakable == 0) return false;

        ContactFilter2D filter = new ContactFilter2D
        {
            useTriggers = true,
            useLayerMask = true
        };
        filter.SetLayerMask(whatIsBreakable);

        int count = Physics2D.OverlapBox(attackOrigin, boxSize, 0f, filter, breakableOverlapBuffer);
        if (count <= 0) return false;

        bool hitAnyValid = false;
        Vector2 hitDirection = ResolveAttackDirectionVector();
        GameObject attacker = entity != null ? entity.gameObject : gameObject;

        for (int i = 0; i < count; i++)
        {
            Collider2D col = breakableOverlapBuffer[i];
            if (col == null) continue;

            IBreakable breakable = col.GetComponentInParent<IBreakable>();
            if (breakable == null || !hitBreakablesThisSwing.Add(breakable)) continue;

            Vector2 hitPoint = col.ClosestPoint(attackOrigin);
            BreakHitResult result = breakable.TryHit(new BreakHitInfo(
                BreakAttackSource.Nail,
                Player_Abilities.SpellTier.Base,
                damage,
                hitPoint,
                hitDirection,
                attacker));

            if (result == BreakHitResult.Damaged || result == BreakHitResult.Broken)
            {
                hitAnyValid = true;
            }
            // BrokenDecorative shatters props cleanly without triggering player hit recoil or pogo.
        }

        return hitAnyValid;
    }

    private Vector2 ResolveAttackDirectionVector()
    {
        if (hasCustomStrikeSpec && activeStrikeSpec.Direction.sqrMagnitude > 0.001f)
        {
            return activeStrikeSpec.Direction.normalized;
        }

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
        if (hasCustomStrikeSpec)
        {
            switch (activeStrikeSpec.RecoilMode)
            {
                case BladeSlashRecoilMode.Horizontal:
                    ApplyRecoil();
                    break;
                case BladeSlashRecoilMode.Pogo:
                    ApplyPogo();
                    break;
                case BladeSlashRecoilMode.RecoilDown:
                    ApplyRecoilDown();
                    break;
                case BladeSlashRecoilMode.None:
                default:
                    break;
            }
            return;
        }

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
        if (damageable is Enemy_Health enemyHealth && (enemyHealth.IsDead || enemyHealth.IsInvulnerable || enemyHealth.IsEvadingHit)) return false;
        if (damageable is Entity_Health health && health.IsDead) return false;
        return true;
    }

    /// <summary>
    /// Resolves the active hitbox center transform corresponding to <see cref="currentAttackDir"/>.
    /// </summary>
    /// <returns>The directional check transform, or the root transform when unassigned.</returns>
    public Transform GetCurrentCheckTransform() => GetCurrentCheckTransform(currentAttackDir);

    /// <summary>
    /// Resolves the hitbox center transform for <paramref name="dir"/>.
    /// </summary>
    public Transform GetCurrentCheckTransform(AttackDirection dir)
    {
        switch (dir)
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

    /// <summary>
    /// Returns the overlap box dimensions configured for <paramref name="dir"/>.
    /// </summary>
    public Vector2 GetBoxSizeForDirection(AttackDirection dir)
    {
        switch (dir)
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

    private Vector2 GetCurrentBoxSize() => GetBoxSizeForDirection(currentAttackDir);

    private void ApplyPogo()
    {
        if (entity is Player player)
        {
            player.BeginPogoBounce(pogoBounceForce, pogoBounceDuration);
            return;
        }

        entity.rb.linearVelocity = new Vector2(entity.rb.linearVelocity.x, pogoBounceForce);
    }

    private void ApplyRecoil()
    {
        if (recoilPower == Vector2.zero || entity == null) return;
        if (entity is Player player)
        {
            player.BeginHorizontalRecoil(-entity.facingDir, recoilPower.x, recoilSteps);
            return;
        }

        float verticalVelocity = Mathf.Approximately(recoilPower.y, 0f) && entity.rb != null
            ? entity.rb.linearVelocity.y
            : recoilPower.y;
        Vector2 recoil = new Vector2(-entity.facingDir * recoilPower.x, verticalVelocity);
        entity.ReceiveKnockback(recoil, recoilDuration);
    }

    private void ApplyTerrainRecoil()
    {
        if (entity == null || entity.rb == null) return;
        if (entity is Player player)
        {
            player.BeginHorizontalRecoil(-entity.facingDir, terrainRecoilSpeed, recoilSteps);
            return;
        }

        Vector2 recoil = new Vector2(-entity.facingDir * terrainRecoilSpeed, entity.rb.linearVelocity.y);
        entity.ReceiveKnockback(recoil, terrainRecoilDuration);
    }

    private void ApplyRecoilDown()
    {
        if (entity == null || entity.rb == null) return;
        Vector2 vel = entity.rb.linearVelocity;
        if (vel.y > 0f)
        {
            entity.rb.linearVelocity = new Vector2(vel.x, 0f);
        }
    }

    private bool TryHandleSpikeOrBlockTink(Vector2 attackOrigin, Vector2 boxSize)
    {
        if (whatIsPogoable == 0) return false;

        ContactFilter2D filter = new ContactFilter2D
        {
            useTriggers = true,
            useLayerMask = true
        };
        filter.SetLayerMask(whatIsPogoable);

        int count = Physics2D.OverlapBox(attackOrigin, boxSize, 0f, filter, spikeOverlapBuffer);
        if (count <= 0) return false;

        Collider2D hitCol = spikeOverlapBuffer[0];
        Vector2 hitPoint = ResolveTinkHitPoint(hitCol, attackOrigin, boxSize);
        GameObject attacker = entity != null ? entity.gameObject : gameObject;
        EventBus.Publish(new TerrainThunkEvent(attacker, hitPoint, ResolveAttackDirectionVector(), true));
        EventBus.Publish(new HitStopRequestedEvent(0.03f, 0f, 0.04f, 0.04f));
        EventBus.Publish(new CameraShakeEvent(CameraShakeCue.Small));

        switch (currentAttackDir)
        {
            case AttackDirection.Down:
                ApplyPogo();
                break;
            case AttackDirection.Up:
                ApplyRecoilDown();
                break;
            case AttackDirection.Side:
                if (!hasCustomStrikeSpec || !activeStrikeSpec.SuppressTerrainRecoil)
                {
                    ApplyTerrainRecoil();
                }
                break;
        }

        return true;
    }

    private Vector2 ResolveTinkHitPoint(Collider2D hitCol, Vector2 attackOrigin, Vector2 boxSize)
    {
        if (hitCol == null) return attackOrigin;

        if (hitCol is BoxCollider2D)
        {
            Bounds b = hitCol.bounds;
            switch (currentAttackDir)
            {
                case AttackDirection.Up:
                    return new Vector2(attackOrigin.x, Mathf.Max(b.min.y, attackOrigin.y));
                case AttackDirection.Down:
                    return new Vector2(attackOrigin.x, Mathf.Min(b.max.y, attackOrigin.y));
                case AttackDirection.Side:
                default:
                    float dirX = ResolveAttackDirectionVector().x;
                    int dir = dirX != 0f ? (dirX > 0f ? 1 : -1) : (entity != null ? entity.facingDir : 1);
                    return new Vector2(dir > 0 ? b.min.x : b.max.x, attackOrigin.y);
            }
        }

        Vector2 playerCenter = mainCollider != null ? (Vector2)mainCollider.bounds.center : (Vector2)transform.position;
        Vector2 castDir = ResolveAttackDirectionVector();
        float dist = Vector2.Distance(playerCenter, attackOrigin) + Mathf.Max(boxSize.x, boxSize.y) * 0.5f;
        ContactFilter2D filter = new ContactFilter2D
        {
            useTriggers = true,
            useLayerMask = true
        };
        filter.SetLayerMask(whatIsPogoable);

        int castCount = Physics2D.BoxCast(playerCenter, new Vector2(0.35f, 0.35f), 0f, castDir, filter, terrainCastBuffer, dist);
        if (castCount > 0 && terrainCastBuffer[0].collider != null)
        {
            return terrainCastBuffer[0].point;
        }

        return hitCol.ClosestPoint(playerCenter);
    }

    private IEnumerator CheckForTerrainThunkCo(AttackDirection attackDir, Vector2? customCastDir = null, bool suppressRecoil = false)
    {
        float timer = nailTerrainCheckTime;
        Vector2 size = new Vector2(0.45f, 0.45f);
        ContactFilter2D filter = new ContactFilter2D
        {
            useTriggers = false,
            useLayerMask = true
        };
        filter.SetLayerMask(whatIsTerrain);

        while (timer > 0f)
        {
            Bounds bounds = mainCollider != null ? mainCollider.bounds : new Bounds(transform.position, Vector3.one);
            Vector2 origin;
            Vector2 castDir;
            float dist;

            switch (attackDir)
            {
                case AttackDirection.Up:
                    origin = new Vector2(bounds.center.x, bounds.max.y);
                    castDir = Vector2.up;
                    dist = 1.5f;
                    break;
                case AttackDirection.Down:
                    origin = new Vector2(bounds.center.x, bounds.min.y);
                    castDir = Vector2.down;
                    dist = 1.5f;
                    break;
                case AttackDirection.Side:
                default:
                    origin = new Vector2(bounds.center.x, bounds.center.y + 0.25f);
                    castDir = customCastDir.HasValue && customCastDir.Value.sqrMagnitude > 0.001f
                        ? customCastDir.Value.normalized
                        : Vector2.right * (entity != null ? entity.facingDir : 1);
                    dist = 2f;
                    break;
            }

            int hitCount = Physics2D.BoxCast(origin, size, 0f, castDir, filter, terrainCastBuffer, dist);
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = terrainCastBuffer[i];
                if (hit.collider == null || hit.collider.isTrigger) continue;

                NonThunker nonThunker = hit.collider.GetComponent<NonThunker>();
                if (nonThunker != null && nonThunker.active) continue;

                GameObject attacker = entity != null ? entity.gameObject : gameObject;
                EventBus.Publish(new TerrainThunkEvent(attacker, hit.point, castDir, false));

                if (!suppressRecoil)
                {
                    if (attackDir == AttackDirection.Side)
                    {
                        ApplyTerrainRecoil();
                    }
                    else if (attackDir == AttackDirection.Up)
                    {
                        ApplyRecoilDown();
                    }
                }

                terrainCheckCo = null;
                yield break;
            }

            timer -= Time.deltaTime;
            yield return null;
        }

        terrainCheckCo = null;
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
