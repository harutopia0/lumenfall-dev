using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;
using Lumenfall.Core;

/// <summary>
/// Sustains high-speed horizontal Super Dash flight at zero gravity until cancelled mid-air, damaged, or halted by a forward wall.
/// </summary>
public class Player_AstralSurgeState : PlayerState
{
    private int launchDir;
    private float cancelableTimer;
    private bool transitioningToAirBrake;
    private readonly HashSet<Collider2D> hitEnemies = new HashSet<Collider2D>();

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
        hitEnemies.Clear();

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

        if (player.health != null)
        {
            player.health.OnDamaged += HandleDamagedWhileFlying;
        }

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

        if (player.health != null)
        {
            player.health.OnDamaged -= HandleDamagedWhileFlying;
        }
        hitEnemies.Clear();

        player.playerVfx.SetAstralSurgeTrail(false);
        player.playerAudio?.SetAstralSurgeFlightLoop(false);
        if (!transitioningToAirBrake)
        {
            rb.gravityScale = player.defaultGravityScale;
        }
    }

    private void DealAstralSurgeContactDamage()
    {
        if (player.astralSurgeDamage <= 0f || player.astralSurgeWhatIsEnemy == 0) return;

        Vector2 center = (Vector2)player.transform.position + new Vector2(player.astralSurgeHitboxOffset.x * launchDir, player.astralSurgeHitboxOffset.y);
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, player.astralSurgeHitboxSize, 0f, player.astralSurgeWhatIsEnemy);
        foreach (Collider2D col in hits)
        {
            if (col == null || !hitEnemies.Add(col)) continue;

            IDamageable damageable = col.GetComponent<IDamageable>();
            if (damageable == null) continue;
            if (damageable is Entity_Health h && h.IsDead) continue;

            if (damageable is Enemy_Health enemyHealth)
            {
                enemyHealth.TakeDamage(player.astralSurgeDamage, player.transform, ignoreEvasion: true);
            }
            else
            {
                damageable.TakeDamage(player.astralSurgeDamage, player.transform);
            }

            EventBus.Publish(new CombatHitEvent(player.gameObject, col, col.bounds.center, new Vector2(launchDir, 0f), player.astralSurgeDamage));
        }
    }

    private void HandleDamagedWhileFlying()
    {
        if (stateMachine.currentState != this) return;
        transitioningToAirBrake = false;
        stateMachine.ChangeState(player.fallState);
    }
}
