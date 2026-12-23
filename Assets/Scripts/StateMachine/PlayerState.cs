using UnityEngine;

/// <summary>
/// Abstract base class for all <see cref="Player"/> FSM states providing shared Gale Step / Umbral Veil checks,
/// vertical velocity animator syncing, and spell cast dispatch.
/// </summary>
public abstract class PlayerState : EntityState
{
    protected Player player;
    protected PlayerInputSet input;

    /// <summary>
    /// Gets whether the player can initiate Gale Step / Umbral Veil while in this state.
    /// </summary>
    public virtual bool CanGaleStepDuringState => true;

    /// <summary>
    /// Initializes a new player state bound to <paramref name="player"/> and <paramref name="stateMachine"/>.
    /// </summary>
    public PlayerState(Player player, StateMachine stateMachine, string animBoolName) : base(stateMachine, animBoolName)
    {
        this.player = player;

        this.anim = player.anim;
        this.rb = player.rb;
        this.input = player.input;
    }

    /// <summary>
    /// Runs base entity state updates and transitions to <see cref="Player.galeStepState"/> if dash input is valid.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (!player.IsInputIgnored && (input.Player.Dash.WasPressedThisFrame() || player.dashBufferTimer > 0f) && CanGaleStep())
        {
            player.dashBufferTimer = 0f;
            stateMachine.ChangeState(player.galeStepState);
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
    /// Attempts to resolve and consume spell Lumen cost via <see cref="Player_Spells.TryConsumeSpell"/> and transition to the resolved spell state.
    /// </summary>
    /// <returns><c>true</c> if a spell was cast and state transitioned; otherwise <c>false</c>.</returns>
    protected bool TryTransitionToSpellState()
    {
        if (!player.spells.TryConsumeSpell(player.moveInput, out Player_Spells.SpellCastType spellType, out Player_Abilities.SpellTier tier))
        {
            return false;
        }

        player.health?.ClearPostSpellInvulnerability();
        anim?.SetInteger("spellTier", (int)tier);

        switch (spellType)
        {
            case Player_Spells.SpellCastType.AstralWail:
                stateMachine.ChangeState(player.astralWailState);
                break;
            case Player_Spells.SpellCastType.StarfallSlam:
                stateMachine.ChangeState(player.starfallAnticState);
                break;
            default:
                stateMachine.ChangeState(player.lumenBoltState);
                break;
        }

        return true;
    }

    private bool CanGaleStep()
    {
        if (player.abilities != null && !player.abilities.HasGaleStep)
        {
            return false;
        }

        if (stateMachine.currentState is PlayerState playerState && !playerState.CanGaleStepDuringState)
        {
            return false;
        }

        if (stateMachine.currentState != player.briarClingState)
        {
            int intendedDir = player.moveInput.x != 0 ? (int)Mathf.Sign(player.moveInput.x) : player.facingDir;
            if (player.wallDetected && intendedDir == player.facingDir)
            {
                return false;
            }
        }

        if (Time.time < player.lastGaleStepTime + player.galeStepCooldown)
        {
            return false;
        }

        if (!player.groundDetected && !player.canAirGaleStep)
        {
            return false;
        }

        return true;
    }
}
