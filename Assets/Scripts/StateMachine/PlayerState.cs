using UnityEngine;

/// <summary>
/// Abstract base class for all <see cref="Player"/> FSM states providing shared dash checks,
/// vertical velocity animator syncing, and spell cast dispatch.
/// </summary>
public abstract class PlayerState : EntityState
{
    protected Player player;
    protected PlayerInputSet input;

    /// <summary>
    /// Gets whether the player can initiate a regular dash while in this state.
    /// </summary>
    public virtual bool CanDashDuringState => true;

    /// <summary>
    /// Initializes a new player state bound to <paramref name="player"/> and <paramref name="stateMachine"/>.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> controller.</param>
    /// <param name="stateMachine">Parent FSM controller.</param>
    /// <param name="animBoolName">Animator boolean parameter controlled by this state.</param>
    public PlayerState(Player player, StateMachine stateMachine, string animBoolName) : base(stateMachine, animBoolName)
    {
        this.player = player;

        this.anim = player.anim;
        this.rb = player.rb;
        this.input = player.input;
    }

    /// <summary>
    /// Runs base entity state updates and transitions to <see cref="Player.dashState"/> if dash input is valid.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (!player.IsInputIgnored && input.Player.Dash.WasPressedThisFrame() && CanDash())
        {
            stateMachine.ChangeState(player.dashState);
        }
    }

    /// <summary>
    /// Synchronizes animator <c>yVelocity</c> float parameter from the player rigidbody.
    /// </summary>
    public override void UpdateAnimationParameters()
    {
        base.UpdateAnimationParameters();

        anim.SetFloat("yVelocity", rb.linearVelocity.y);
    }

    /// <summary>
    /// Attempts to consume spell SOUL cost via <see cref="Player_Spells.TryConsumeSpell"/> and transition to the resolved spell state.
    /// </summary>
    /// <returns><c>true</c> if a spell was cast and state transitioned; otherwise <c>false</c>.</returns>
    protected bool TryTransitionToSpellState()
    {
        if (!player.spells.TryConsumeSpell(player.moveInput, out Player_Spells.SpellCastType spellType))
        {
            return false;
        }

        switch (spellType)
        {
            case Player_Spells.SpellCastType.Scream:
                stateMachine.ChangeState(player.screamState);
                break;
            case Player_Spells.SpellCastType.DesolateDive:
                stateMachine.ChangeState(player.diveAnticState);
                break;
            default:
                stateMachine.ChangeState(player.fireballState);
                break;
        }

        return true;
    }

    private bool CanDash()
    {
        if (stateMachine.currentState is PlayerState playerState && !playerState.CanDashDuringState)
        {
            return false;
        }

        int intendedDashDir = player.moveInput.x != 0 ? (int)Mathf.Sign(player.moveInput.x) : player.facingDir;
        if (player.wallDetected && intendedDashDir == player.facingDir)
        {
            return false;
        }

        if (Time.time < player.lastDashTime + player.dashCooldown)
        {
            return false;
        }

        if (!player.groundDetected && !player.canAirDash)
        {
            return false;
        }

        return true;
    }
}
