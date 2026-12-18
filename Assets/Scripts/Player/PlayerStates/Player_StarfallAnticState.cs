using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Handles Starfall Slam / Abyssal Cataclysm anticipation hop/hover before transitioning into downward plunge.
/// </summary>
public class Player_StarfallAnticState : PlayerState
{
    public override bool CanGaleStepDuringState => false;

    public Player_StarfallAnticState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        anim.SetInteger("spellTier", (int)(player.spells != null ? player.spells.ActiveSpellTier : Player_Abilities.SpellTier.Base));
        base.Enter();

        player.ResetFallTimer();
        Player_Spells spells = player.spells;
        stateTimer = spells.StarfallAnticDuration;

        rb.gravityScale = 0f;
        float initialLift = player.groundDetected ? spells.StarfallHopForce : spells.StarfallAirLiftForce;
        rb.linearVelocity = new Vector2(0f, initialLift);

        player.playerVfx.SetStarfallChargeVfx(true);
        EventBus.Publish(new CameraShakeEvent(spells.StarfallSlam.anticTrauma));
        player.playerAudio?.PlayStarfallAntic();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        float factor = Mathf.Pow(player.spells.StarfallAnticDeceleration, Time.fixedDeltaTime / 0.02f);
        float nextY = rb.linearVelocity.y * factor;
        if (Mathf.Abs(nextY) < 0.05f) nextY = 0f;
        rb.linearVelocity = new Vector2(0f, nextY);
    }

    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (stateTimer <= 0f)
        {
            stateMachine.ChangeState(player.starfallPlungeState);
        }
    }

    public override void Exit()
    {
        base.Exit();
        player.playerVfx.SetStarfallChargeVfx(false);
        rb.gravityScale = player.defaultGravityScale;
    }
}
