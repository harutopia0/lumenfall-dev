using UnityEngine;

/// <summary>
/// Brief non-lethal damage recoil state driving the knockback animation and locking dashes
/// while preserving active physics gravity so enemy/projectile hits arc cleanly.
/// </summary>
public class Player_HurtState : PlayerState
{
    /// <summary>
    /// Gets whether dashing is permitted during knockback hurt stagger; always <c>false</c>.
    /// </summary>
    public override bool CanDashDuringState => false;

    /// <summary>
    /// Initializes a new hurt-recoil state instance.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    public Player_HurtState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Restores active physics gravity immediately (in case a zero-gravity dash was interrupted) and starts the minimum hurt timer.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        if (rb != null)
        {
            rb.simulated = true;
            rb.gravityScale = player.defaultGravityScale;
        }

        stateTimer = player.HurtMinDuration;
    }

    /// <summary>
    /// Exits once knockback override finishes and minimum stagger duration has elapsed.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;
        if (player.IsKnocked || stateTimer > 0f) return;

        stateMachine.ChangeState(player.groundDetected ? player.idleState : player.fallState);
    }
}
