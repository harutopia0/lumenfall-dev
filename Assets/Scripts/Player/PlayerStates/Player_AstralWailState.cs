using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Casts Astral Wail (Lv1) or Void Tempest (Lv2) upward across the 4 <c>export_alt</c> phases
/// (Antic 0.10s -> Burst 0.30s -> EndRoar 0.15s -> End 0.05s) while suspending gravity and velocity.
/// </summary>
public class Player_AstralWailState : PlayerState
{
    private enum Phase
    {
        Antic = 0,
        Burst = 1,
        EndRoar = 2,
        End = 3
    }

    private Player_Abilities.SpellTier activeTier = Player_Abilities.SpellTier.Base;
    private Phase currentPhase = Phase.Antic;
    private float phaseTimer;

    public override bool CanGaleStepDuringState => false;

    public Player_AstralWailState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        activeTier = player.spells != null ? player.spells.ActiveSpellTier : Player_Abilities.SpellTier.Base;
        anim.SetInteger("spellTier", (int)activeTier);
        anim.SetInteger("astralWailPhase", 0);

        base.Enter();

        currentPhase = Phase.Antic;
        phaseTimer = player.spells != null ? player.spells.AstralWail.anticDuration : 0.10f;

        player.ResetFallTimer();
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;

        bool upgraded = activeTier == Player_Abilities.SpellTier.Upgraded;
        if (upgraded)
        {
            player.playerAudio?.PlayVoidTempestCast();
        }
        else
        {
            player.playerAudio?.PlayAstralWailCast();
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        rb.linearVelocity = Vector2.zero;
    }

    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        phaseTimer -= Time.deltaTime;
        if (phaseTimer > 0f) return;

        Player_Spells.AstralWailSettings cfg = player.spells != null
            ? player.spells.AstralWail
            : new Player_Spells.AstralWailSettings { anticDuration = 0.10f, burstDuration = 0.30f, endRoarDuration = 0.15f, endDuration = 0.05f, lv1CameraTrauma = 0.45f, lv2CameraTrauma = 0.65f };

        switch (currentPhase)
        {
            case Phase.Antic:
                currentPhase = Phase.Burst;
                phaseTimer = cfg.burstDuration;
                anim.SetInteger("astralWailPhase", 1);
                player.spells?.TriggerAstralWailCast(activeTier);
                bool upgraded = activeTier == Player_Abilities.SpellTier.Upgraded;
                EventBus.Publish(new CameraShakeEvent(upgraded ? cfg.lv2CameraTrauma : cfg.lv1CameraTrauma));
                break;

            case Phase.Burst:
                currentPhase = Phase.EndRoar;
                phaseTimer = cfg.endRoarDuration;
                break;

            case Phase.EndRoar:
                currentPhase = Phase.End;
                phaseTimer = cfg.endDuration;
                anim.SetInteger("astralWailPhase", 2);
                break;

            case Phase.End:
                if (player.groundDetected)
                {
                    stateMachine.ChangeState(player.moveInput.x != 0 ? (EntityState)player.runState : player.idleState);
                }
                else
                {
                    stateMachine.ChangeState(player.fallState);
                }
                break;
        }
    }

    public override void Exit()
    {
        anim.SetInteger("astralWailPhase", 0);
        base.Exit();

        rb.gravityScale = player.defaultGravityScale;
    }
}
