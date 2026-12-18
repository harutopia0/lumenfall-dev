using UnityEngine;

/// <summary>
/// Airborne descending state handling fall gravity multiplier, terminal fall velocity clamping,
/// mid-air jumps, wall slide entry, and normal vs. hard landing transitions.
/// </summary>
public class Player_FallState : Player_AiredState
{
    /// <summary>
    /// Initializes a new falling state instance.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    public Player_FallState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Applies downward fall gravity scaling on entering free-fall.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        UpdateGravity();
    }

    /// <summary>
    /// Updates fall gravity scaling and clamps downward speed to <see cref="Player.maxFallSpeed"/>.
    /// </summary>
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        UpdateGravity();
        if (rb.linearVelocity.y < -player.maxFallSpeed)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, -player.maxFallSpeed);
        }
    }

    /// <summary>
    /// Checks buffered/double jumps, ground landing, and wall-slide transitions each frame.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;
        if (TryHandleAirborneJump()) return;

        if (player.groundDetected)
        {
            HandleGroundedTransition();
            return;
        }

        if (player.wallDetected && (player.abilities == null || player.abilities.HasBriarGrip))
        {
            stateMachine.ChangeState(player.briarClingState);
        }
    }

    /// <summary>
    /// Restores default rigidbody gravity scale when leaving the fall state.
    /// </summary>
    public override void Exit()
    {
        base.Exit();

        rb.gravityScale = player.defaultGravityScale;
    }

    private bool TryHandleAirborneJump()
    {
        if (player.jumpBufferTimer > 0 && player.coyoteTimer > 0)
        {
            player.jumpBufferTimer = 0;
            player.coyoteTimer = 0;
            stateMachine.ChangeState(player.jumpState);
            return true;
        }

        if (input.Player.Jump.WasPressedThisFrame() && player.canSeraphJump && (player.abilities == null || player.abilities.HasSeraphWings))
        {
            player.jumpBufferTimer = 0;
            stateMachine.ChangeState(player.seraphJumpState);
            return true;
        }

        return false;
    }

    private void HandleGroundedTransition()
    {
        if (player.ShouldHardLand())
        {
            stateMachine.ChangeState(player.hardLandState);
        }
        else if (player.moveInput.x != 0)
        {
            stateMachine.ChangeState(player.runState);
        }
        else
        {
            stateMachine.ChangeState(player.landState);
        }
    }

    private void UpdateGravity()
    {
        if (rb.linearVelocity.y < 0)
        {
            rb.gravityScale = player.defaultGravityScale * player.fallGravityMultiplier;
        }
        else
        {
            rb.gravityScale = player.defaultGravityScale;
        }
    }
}
