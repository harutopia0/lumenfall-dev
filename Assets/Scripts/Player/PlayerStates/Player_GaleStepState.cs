using UnityEngine;

/// <summary>
/// Executes a fixed-speed horizontal Gale Step (base) or Umbral Veil (upgraded shadow dash)
/// at zero gravity until duration expiry or forward wall contact.
/// Umbral Veil grants enemy/projectile combat invulnerability and excludes the Enemy physics layer for smooth phase-through.
/// </summary>
public class Player_GaleStepState : PlayerState
{
    private float dashTimer;
    private int dashDir;
    private bool hasSavedExcludeLayers;
    private LayerMask savedExcludeLayers;

    /// <summary>Gets whether the active dash is an Umbral Veil shadow dash.</summary>
    public bool IsUmbralVeilDash { get; private set; }

    /// <summary>Gets whether dashing is permitted while already dashing; always <c>false</c>.</summary>
    public override bool CanGaleStepDuringState => false;

    public Player_GaleStepState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        IsUmbralVeilDash = player.IsUmbralVeilReady;

        triggerCalled = false;
        anim.SetBool(IsUmbralVeilDash ? "umbralVeil" : animBoolName, true);

        player.ResetFallTimer();
        player.lastGaleStepTime = Time.time;
        if (!player.groundDetected)
        {
            player.canAirGaleStep = false;
        }

        bool startedFromWallCling = player.wallDetected && !player.groundDetected;
        dashDir = startedFromWallCling
            ? -player.facingDir
            : (player.moveInput.x != 0 ? (int)Mathf.Sign(player.moveInput.x) : player.facingDir);
        dashTimer = player.galeStepDuration;

        rb.gravityScale = 0f;

        player.HandleFlip(dashDir);
        player.SetVelocity(player.galeStepSpeed * dashDir, 0f);
        player.RefreshWallDetection();

        player.playerAudio?.PlayGaleStep();
        if (IsUmbralVeilDash)
        {
            player.umbralVeilTimer = player.umbralVeilCooldown;
            player.health?.SetUmbralVeilInvincible(true);

            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer >= 0)
            {
                savedExcludeLayers = rb.excludeLayers;
                hasSavedExcludeLayers = true;
                rb.excludeLayers = savedExcludeLayers | (1 << enemyLayer);
            }

            player.playerVfx.PlayUmbralVeilVfx(player.transform.position, player.transform.rotation, player.facingDir);
            player.playerVfx.SetUmbralVeilParticles(true);
            player.playerVfx.StartUmbralVeilRechargeVfx(player.umbralVeilCooldown);
            player.playerAudio?.PlayUmbralVeil();
        }
        else
        {
            player.playerVfx.PlayGaleStepVfx(player.transform.position, player.transform.rotation, player.facingDir);
            if (player.groundDetected)
            {
                player.playerVfx.PlayGaleStepPuffVfx(player.GetFeetPosition(), player.facingDir);
            }
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        dashTimer -= Time.fixedDeltaTime;
        player.SetVelocity(player.galeStepSpeed * dashDir, 0f);
    }

    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (dashTimer <= 0f)
        {
            if (player.bladeArts != null && player.bladeArts.TryConsumePendingGaleRend())
            {
                return;
            }

            if (player.groundDetected)
            {
                stateMachine.ChangeState(player.moveInput.x != 0
                    ? (EntityState)player.runState
                    : player.galeStepToIdleState);
            }
            else if (player.wallDetected && (player.abilities == null || player.abilities.HasBriarGrip))
            {
                stateMachine.ChangeState(player.briarClingState);
            }
            else
            {
                stateMachine.ChangeState(player.fallState);
            }
        }
    }

    public override void Exit()
    {
        RestoreCollisionSafety();
        anim.SetBool("umbralVeil", false);
        IsUmbralVeilDash = false;

        base.Exit();

        if (player.groundDetected && player.moveInput.x == 0f)
        {
            player.SetVelocity(0f, 0f);
        }
        else if (!player.groundDetected)
        {
            player.SetVelocity(player.moveInput.x * player.moveSpeed, 0f);
        }
        rb.gravityScale = player.defaultGravityScale;
    }

    /// <summary>
    /// Ensures Umbral Veil invulnerability, Enemy layer exclusion, and particles are cleanly restored on disable/reset.
    /// </summary>
    public void RestoreCollisionSafety()
    {
        player.health?.SetUmbralVeilInvincible(false);
        if (hasSavedExcludeLayers && rb != null)
        {
            rb.excludeLayers = savedExcludeLayers;
            hasSavedExcludeLayers = false;
        }
        player.playerVfx?.SetUmbralVeilParticles(false);
    }
}
