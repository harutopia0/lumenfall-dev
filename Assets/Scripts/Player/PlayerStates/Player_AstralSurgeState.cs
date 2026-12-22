using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Sustains high-speed horizontal Super Dash flight at zero gravity until cancelled mid-air, damaged, or halted by a forward wall.
/// </summary>
public class Player_AstralSurgeState : PlayerState
{
    private int launchDir;
    private float cancelableTimer;
    private bool transitioningToAirBrake;
    private readonly HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();

    public override bool CanGaleStepDuringState => false;

    public Player_AstralSurgeState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    public bool ResumeFromSceneTransition { get; set; }

    public override void Enter()
    {
        base.Enter();

        player.ResetFallTimer();
        rb.gravityScale = 0;
        player.canAirGaleStep = true;
        player.canSeraphJump = true;
        cancelableTimer = player.astralSurgeCancelableDelay;
        transitioningToAirBrake = false;
        hitTargets.Clear();

        bool resumingTransition = ResumeFromSceneTransition;
        ResumeFromSceneTransition = false;

        if (!resumingTransition && player.wallDetected)
        {
            player.Flip();
        }
        else
        {
            player.RefreshWallDetection();
        }

        launchDir = player.facingDir;

        if (!resumingTransition)
        {
            player.playerVfx.PlayAstralSurgeBurstVfx(player.transform.position, player.transform.rotation, launchDir);
            player.playerAudio?.PlayAstralSurgeBurst();
            EventBus.Publish(new CameraShakeEvent(CameraShakeCue.SuperDash));
        }
        else
        {
            cancelableTimer = Mathf.Max(player.astralSurgeCancelableDelay, 0.25f);
        }

        player.playerVfx.SetAstralSurgeTrail(true);
        player.playerAudio?.SetAstralSurgeFlightLoop(true);

        DealAstralSurgeContactDamage();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        player.SetVelocity(launchDir * player.astralSurgeSpeed, 0);
        DealAstralSurgeContactDamage();
    }

    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (cancelableTimer > 0f)
        {
            cancelableTimer -= Time.deltaTime;
        }

        if (cancelableTimer <= 0f && !player.IsInputIgnored && (input.Player.Jump.WasPressedThisFrame() || input.Player.SuperDash.WasPressedThisFrame()))
        {
            transitioningToAirBrake = true;
            stateMachine.ChangeState(player.astralSurgeBrakeState);
            return;
        }

        if (player.wallDetected && player.facingDir == launchDir)
        {
            stateMachine.ChangeState(player.astralSurgeImpactState);
            return;
        }
    }

    public override void Exit()
    {
        base.Exit();

        hitTargets.Clear();

        player.playerVfx.SetAstralSurgeTrail(false);
        player.playerAudio?.SetAstralSurgeFlightLoop(false);
        if (!transitioningToAirBrake)
        {
            rb.gravityScale = player.defaultGravityScale;
        }
    }

    /// <summary>
    /// Resolves Super Dash contact damage against <paramref name="enemyCol"/> before enemy contact damage runs,
    /// ensuring weak enemies (&lt;= 10 HP) die cleanly without interrupting flight.
    /// </summary>
    public void TryDamageEnemyBeforeContact(Collider2D enemyCol)
    {
        if (enemyCol == null || stateMachine.currentState != this) return;
        TryDamageCollider(enemyCol);
    }

    private void DealAstralSurgeContactDamage()
    {
        if (player.astralSurgeDamage <= 0f || player.astralSurgeWhatIsEnemy == 0) return;

        float lead = Mathf.Abs(player.astralSurgeSpeed) * Time.fixedDeltaTime;
        Vector2 sweptSize = new Vector2(player.astralSurgeHitboxSize.x + lead, player.astralSurgeHitboxSize.y);
        Vector2 center = (Vector2)player.transform.position + new Vector2(
            (player.astralSurgeHitboxOffset.x + lead * 0.5f) * launchDir,
            player.astralSurgeHitboxOffset.y);
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, sweptSize, 0f, player.astralSurgeWhatIsEnemy);
        foreach (Collider2D col in hits)
        {
            TryDamageCollider(col);
        }
    }

    private bool TryDamageCollider(Collider2D col)
    {
        if (col == null) return false;

        IDamageable damageable = col.GetComponent<IDamageable>() ?? col.GetComponentInParent<IDamageable>();
        if (damageable == null || !hitTargets.Add(damageable)) return false;
        if (damageable is Entity_Health h && h.IsDead) return false;

        if (damageable is Enemy_Health enemyHealth)
        {
            enemyHealth.TakeDamage(player.astralSurgeDamage, player.transform, ignoreEvasion: true);
        }
        else
        {
            damageable.TakeDamage(player.astralSurgeDamage, player.transform);
        }

        EventBus.Publish(new CombatHitEvent(player.gameObject, col, col.bounds.center, new Vector2(launchDir, 0f), player.astralSurgeDamage));

        if (damageable is Entity_Health postHealth && postHealth.IsDead)
        {
            EventBus.Publish(new HitStopRequestedEvent(0.03f, 0f, 0.04f, 0.04f));
            EventBus.Publish(new CameraShakeEvent(CameraShakeCue.EnemyKill));
        }

        return true;
    }
}
