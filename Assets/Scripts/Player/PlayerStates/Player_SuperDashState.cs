using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Sustains high-speed horizontal Super Dash flight at zero gravity until cancelled mid-air, damaged, or halted by a forward wall.
/// </summary>
public class Player_SuperDashState : PlayerState
{
    private int launchDir;
    private float cancelableTimer;
    private bool transitioningToAirBrake;
    private readonly HashSet<Collider2D> hitEnemies = new HashSet<Collider2D>();

    /// <summary>
    /// Gets whether regular dashing is permitted during Super Dash flight; always <c>false</c>.
    /// </summary>
    public override bool CanDashDuringState => false;

    /// <summary>
    /// Initializes a new Super Dash flight state instance.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    public Player_SuperDashState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    public bool ResumeFromSceneTransition { get; set; }

    /// <summary>
    /// Suspends gravity, restores air charges, flips away from wall if wall-charged, activates flight VFX, and applies burst damage.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        player.ResetFallTimer();
        rb.gravityScale = 0;
        player.canAirDash = true;
        player.canDoubleJump = true;
        cancelableTimer = player.superDashCancelableDelay;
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
            player.playerVfx.PlaySuperDashBurstVfx(player.transform.position, player.transform.rotation, launchDir);
            player.playerAudio?.PlaySuperDashBurst();
        }
        else
        {
            cancelableTimer = Mathf.Max(player.superDashCancelableDelay, 0.25f);
        }

        player.playerVfx.SetSuperDashTrail(true);
        player.playerAudio?.SetSuperDashFlightLoop(true);

        if (player.health != null)
        {
            player.health.OnDamaged += HandleDamagedWhileFlying;
        }

        DealSuperDashContactDamage();
    }

    /// <summary>
    /// Drives constant horizontal flight speed along <see cref="launchDir"/> and evaluates contact damage.
    /// </summary>
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        player.SetVelocity(launchDir * player.superDashSpeed, 0);
        DealSuperDashContactDamage();
    }

    /// <summary>
    /// Handles manual Jump/SuperDash air-brake cancellation (after initial lock) and forward wall-impact detection.
    /// </summary>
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
            stateMachine.ChangeState(player.superDashAirBrakeState);
            return;
        }

        if (player.wallDetected && player.facingDir == launchDir)
        {
            stateMachine.ChangeState(player.superDashHitWallState);
            return;
        }
    }

    /// <summary>
    /// Disables Super Dash trail VFX, detaches damage handler, and restores default gravity when not air-braking.
    /// </summary>
    public override void Exit()
    {
        base.Exit();

        if (player.health != null)
        {
            player.health.OnDamaged -= HandleDamagedWhileFlying;
        }
        hitEnemies.Clear();

        player.playerVfx.SetSuperDashTrail(false);
        player.playerAudio?.SetSuperDashFlightLoop(false);
        if (!transitioningToAirBrake)
        {
            rb.gravityScale = player.defaultGravityScale;
        }
    }

    private void DealSuperDashContactDamage()
    {
        if (player.superDashDamage <= 0f || player.superDashWhatIsEnemy == 0) return;

        Vector2 center = (Vector2)player.transform.position + new Vector2(player.superDashHitboxOffset.x * launchDir, player.superDashHitboxOffset.y);
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, player.superDashHitboxSize, 0f, player.superDashWhatIsEnemy);
        foreach (Collider2D col in hits)
        {
            if (col == null || !hitEnemies.Add(col)) continue;

            IDamageable damageable = col.GetComponent<IDamageable>();
            if (damageable == null) continue;
            if (damageable is Entity_Health h && h.IsDead) continue;

            if (damageable is Enemy_Health enemyHealth)
            {
                enemyHealth.TakeDamage(player.superDashDamage, player.transform, ignoreEvasion: true);
            }
            else
            {
                damageable.TakeDamage(player.superDashDamage, player.transform);
            }

            EventBus.Publish(new CombatHitEvent(player.gameObject, col, col.bounds.center, new Vector2(launchDir, 0f), player.superDashDamage));
        }
    }

    private void HandleDamagedWhileFlying()
    {
        if (stateMachine.currentState != this) return;
        transitioningToAirBrake = false;
        stateMachine.ChangeState(player.fallState);
    }
}
