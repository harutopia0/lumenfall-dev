using UnityEngine;

/// <summary>
/// Handles Desolate Dive anticipation hop/hover before transitioning into downward dive plummet.
/// </summary>
public class Player_DiveAnticState : PlayerState
{
    /// <summary>
    /// Gets whether dashing is permitted during Dive anticipation; always <c>false</c>.
    /// </summary>
    public override bool CanDashDuringState => false;

    private bool wasGroundedOnEnter;
    private float hopTimer;

    /// <summary>
    /// Initializes a new Desolate Dive anticipation state instance.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    public Player_DiveAnticState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Reads Dive timing configuration, suspends gravity, and applies an upward hop if started from ground.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        wasGroundedOnEnter = player.groundDetected;
        Player_Spells spells = player.spells;
        stateTimer = spells.DiveAnticDuration;
        hopTimer = wasGroundedOnEnter ? spells.DiveHopDuration : 0f;

        rb.gravityScale = 0f;
        if (wasGroundedOnEnter)
        {
            rb.linearVelocity = new Vector2(0f, spells.DiveHopForce);
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    /// <summary>
    /// Counts down the initial hop timer and freezes player velocity cleanly before falling.
    /// </summary>
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        if (hopTimer > 0f)
        {
            hopTimer -= Time.fixedDeltaTime;
            if (hopTimer <= 0f)
            {
                rb.linearVelocity = Vector2.zero;
            }
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    /// <summary>
    /// Transitions to <see cref="Player.diveFallState"/> once anticipation time elapses.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (stateTimer <= 0f)
        {
            stateMachine.ChangeState(player.diveFallState);
        }
    }

    /// <summary>
    /// Restores the player's default gravity scale upon exiting anticipation.
    /// </summary>
    public override void Exit()
    {
        base.Exit();

        rb.gravityScale = player.defaultGravityScale;
    }
}
