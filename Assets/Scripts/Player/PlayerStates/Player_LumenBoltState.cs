using UnityEngine;

/// <summary>
/// Casts Lumen Bolt (Lv1) or Eclipse Lance (Lv2) horizontally while hovering at zero gravity until the cast clip finishes.
/// </summary>
public class Player_LumenBoltState : PlayerState
{
    private enum Phase
    {
        Antic,
        CastRecoil
    }

    private Player_Abilities.SpellTier activeTier = Player_Abilities.SpellTier.Base;
    private Phase currentPhase = Phase.Antic;
    private float phaseTimer;
    private float recoilVelocityX;

    public override bool CanGaleStepDuringState => false;

    public Player_LumenBoltState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        if (player.wallDetected && !player.groundDetected)
        {
            player.Flip();
        }

        activeTier = player.spells != null ? player.spells.ActiveSpellTier : Player_Abilities.SpellTier.Base;
        anim.SetInteger("spellTier", (int)activeTier);

        base.Enter();

        currentPhase = Phase.Antic;
        phaseTimer = player.spells != null ? player.spells.LumenBolt.anticDuration : 0.10f;
        recoilVelocityX = 0f;

        player.ResetFallTimer();
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        rb.linearVelocity = currentPhase == Phase.CastRecoil
            ? new Vector2(recoilVelocityX, 0f)
            : Vector2.zero;
    }

    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        phaseTimer -= Time.deltaTime;

        if (currentPhase == Phase.Antic)
        {
            if (phaseTimer <= 0f)
            {
                currentPhase = Phase.CastRecoil;
                phaseTimer = player.spells != null ? player.spells.LumenBolt.castDuration : 0.30f;
                recoilVelocityX = player.spells != null ? player.spells.ExecuteLumenBoltCast(activeTier) : 0f;
                rb.linearVelocity = new Vector2(recoilVelocityX, 0f);
            }
            return;
        }

        if (triggerCalled || phaseTimer <= 0f)
        {
            if (player.groundDetected)
            {
                stateMachine.ChangeState(player.moveInput.x != 0 ? (EntityState)player.runState : player.idleState);
            }
            else
            {
                stateMachine.ChangeState(player.fallState);
            }
        }
    }

    public override void Exit()
    {
        base.Exit();

        rb.linearVelocity = Vector2.zero;
        rb.gravityScale = player.defaultGravityScale;
    }
}
