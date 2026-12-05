using UnityEngine;

/// <summary>
/// Shared airborne movement and input state allowing horizontal steering, spells, and mid-air slashes.
/// </summary>
public class Player_AiredState : PlayerState
{
    /// <summary>
    /// Initializes a new airborne state instance.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    public Player_AiredState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Applies horizontal air steering while preserving vertical velocity.
    /// </summary>
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        if (player.moveInput.x != 0)
        {
            player.SetVelocity(player.moveInput.x * player.moveSpeed, rb.linearVelocity.y);
        }
        else
        {
            player.SetVelocity(0, rb.linearVelocity.y);
        }
    }

    /// <summary>
    /// Checks airborne spell cast and slash inputs alongside base dash transitions.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (input.Player.Cast.WasPressedThisFrame())
        {
            if (TryTransitionToSpellState()) return;
        }

        if (stateMachine.currentState != this) return;

        if (input.Player.Attack.WasPressedThisFrame() && player.CanSlash())
        {
            stateMachine.ChangeState(player.slashState);
        }
    }
}
