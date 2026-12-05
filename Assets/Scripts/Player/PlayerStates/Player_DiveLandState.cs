using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Handles Desolate Dive ground impact shockwave, camera shake, breakable-floor destruction, and landing i-frames.
/// </summary>
public class Player_DiveLandState : PlayerState
{
    private float invulnTimer;

    /// <summary>
    /// Gets whether dashing is permitted during Dive impact recovery; always <c>false</c>.
    /// </summary>
    public override bool CanDashDuringState => false;

    /// <summary>
    /// Initializes a new Desolate Dive landing state instance.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    public Player_DiveLandState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Grants landing i-frames, halts motion, triggers trauma camera shake, and spawns the shockwave or breaks floor tiles.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        player.health.SetInvincible(true);
        invulnTimer = player.spells.DivePostLandInvulnDuration;
        rb.gravityScale = player.defaultGravityScale;
        rb.linearVelocity = Vector2.zero;

        float? groundSurfaceY = null;
        if (player.TryGetGroundSurfaceY(out float surfaceY))
        {
            groundSurfaceY = surfaceY;
            float feetOffset = player.GetColliderFeetOffset();
            Vector2 snappedPos = new Vector2(rb.position.x, surfaceY + feetOffset);
            rb.position = snappedPos;
            player.transform.position = new Vector3(snappedPos.x, snappedPos.y, player.transform.position.z);
            Physics2D.SyncTransforms();
        }

        EventBus.Publish(new CameraShakeEvent(0.75f));
        player.playerAudio?.PlayDiveImpact();

        GameObject shockwave = player.spells.TriggerDiveShockwave(groundSurfaceY);
        if (shockwave == null)
        {
            player.spells.CheckAndBreakFloor();
        }
    }

    /// <summary>
    /// Keeps player velocity zeroed throughout the impact lock frames.
    /// </summary>
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        rb.linearVelocity = Vector2.zero;
    }

    /// <summary>
    /// Waits for impact clip completion and transitions into run, dive-to-idle, or fall (e.g. if floor shattered).
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (invulnTimer > 0f)
        {
            invulnTimer -= Time.deltaTime;
            if (invulnTimer <= 0f)
            {
                player.health.SetInvincible(false);
            }
        }

        if (triggerCalled)
        {
            if (player.groundDetected)
            {
                if (player.moveInput.x != 0)
                    stateMachine.ChangeState(player.runState);
                else
                    stateMachine.ChangeState(player.diveToIdleState);
            }
            else
            {
                stateMachine.ChangeState(player.fallState);
            }
        }
    }

    /// <summary>
    /// Restores gravity scale and clears Dive spell i-frames upon leaving landing state.
    /// </summary>
    public override void Exit()
    {
        base.Exit();

        rb.gravityScale = player.defaultGravityScale;
        player.health.SetInvincible(false);
    }
}
