using UnityEngine;

/// <summary>
/// <c>export_alt</c> <c>HeroController.StartRecoil</c>-parity damage stagger state:
/// Phase 1 (<c>recoilFrozen</c>, 0.25s unscaled) freezes player in place at zero gravity during FreezeMoment;
/// Phase 2 (<c>recoiling</c>, 0.20s) launches player away at constant recoil velocity with zero gravity before restoring control.
/// </summary>
public class Player_HurtState : PlayerState
{
    private float freezeTimer;
    private float recoilTimer;
    private bool inRecoilPhase;
    private Vector2 activeRecoilVelocity;

    /// <summary>
    /// Gets whether dashing is permitted during knockback hurt stagger; always <c>false</c>.
    /// </summary>
    public override bool CanGaleStepDuringState => false;

    public Player_HurtState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        player.CancelPogoBounce();
        player.CancelHorizontalRecoil();
        player.ClearKnockback();
        player.ResetFallTimer();
        player.jumpBufferTimer = 0f;
        player.dashBufferTimer = 0f;
        player.coyoteTimer = 0f;

        int impactFaceDir = -player.PendingHurtRecoilDir;
        player.SetFacing(impactFaceDir > 0 ? FacingDirection.Right : FacingDirection.Left);

        if (anim != null)
        {
            anim.Play("playerRecoil", 0, 0f);
            anim.Update(0f);
        }

        freezeTimer = Mathf.Max(0f, player.PendingHurtFreezeDuration);
        recoilTimer = Mathf.Max(0.01f, player.PendingHurtRecoilDuration);
        inRecoilPhase = freezeTimer <= 0f;

        Vector2 vel = player.PendingHurtRecoilVelocity;
        activeRecoilVelocity = new Vector2(player.PendingHurtRecoilDir * Mathf.Abs(vel.x), vel.y);

        if (rb != null)
        {
            rb.simulated = true;
            rb.gravityScale = 0f;
            rb.linearVelocity = inRecoilPhase ? activeRecoilVelocity : Vector2.zero;
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (rb == null) return;

        rb.gravityScale = 0f;
        rb.linearVelocity = inRecoilPhase ? activeRecoilVelocity : Vector2.zero;
    }

    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (!inRecoilPhase)
        {
            freezeTimer -= Time.unscaledDeltaTime;
            if (freezeTimer <= 0f)
            {
                inRecoilPhase = true;
                if (rb != null)
                {
                    rb.linearVelocity = activeRecoilVelocity;
                }
                if (anim != null)
                {
                    anim.Play("playerRecoil", 0, 0f);
                }
            }
            return;
        }

        recoilTimer -= Time.deltaTime;
        if (recoilTimer <= 0f)
        {
            if (rb != null)
            {
                rb.gravityScale = player.defaultGravityScale;
                rb.linearVelocity = Vector2.zero;
            }

            stateMachine.ChangeState(player.groundDetected ? (EntityState)player.idleState : player.fallState);
        }
    }

    public override void Exit()
    {
        base.Exit();
        player.jumpBufferTimer = 0f;
        player.dashBufferTimer = 0f;
        player.coyoteTimer = 0f;
        if (rb != null)
        {
            rb.gravityScale = player.defaultGravityScale;
        }
    }
}
