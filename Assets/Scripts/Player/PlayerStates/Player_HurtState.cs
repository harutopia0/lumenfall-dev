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
    public override bool CanGaleStepDuringState => false;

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
    /// Restores active physics gravity immediately in case a zero-gravity dash was interrupted.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        player.ResetFallTimer();
        if (rb != null)
        {
            rb.simulated = true;
            rb.gravityScale = player.defaultGravityScale;
        }
    }

    /// <summary>
    /// Exits once the recoil animation trigger and knockback lockout both complete,
    /// transitioning to idle when grounded or fall state when airborne.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;
        if (!triggerCalled || player.IsKnocked) return;

        stateMachine.ChangeState(player.groundDetected ? player.idleState : player.fallState);
    }
}
