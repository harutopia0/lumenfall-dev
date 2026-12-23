using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Executes Gale Rend (Dash Slash): forward dash-momentum cleave with extended horizontal reach
/// and detached world-pinned VFX matching export_alt Dash Slash.
/// </summary>
public class Player_GaleRendState : PlayerState
{
    private readonly HashSet<IDamageable> hitEnemies = new HashSet<IDamageable>();
    private readonly HashSet<IBreakable> hitBreakables = new HashSet<IBreakable>();

    private float elapsed;
    private bool hitboxWindowEnded;
    private bool shakePublished;

    public override bool CanGaleStepDuringState => false;

    public Player_GaleRendState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        player.ResetFallTimer();
        elapsed = 0f;
        hitboxWindowEnded = false;
        shakePublished = false;
        hitEnemies.Clear();
        hitBreakables.Clear();

        if (rb != null)
        {
            rb.gravityScale = 0f;
            float speed = player.bladeArts != null ? player.bladeArts.GaleRendBurstSpeed : 20f;
            rb.linearVelocity = new Vector2(player.facingDir * speed, 0f);
        }

        player.bladeSlash?.ClearAttackBuffer();
        player.bladeArts?.PlayGaleRendVfx(player.facingDir);
        player.bladeArts?.PlaySharpFlash();
        player.bladeArts?.PlaySunderSlashAudio();

        EvaluateStrike();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        float decel = player.bladeArts != null ? player.bladeArts.GaleRendDecelX : 0.75f;
        float hitboxEnd = player.bladeArts != null ? player.bladeArts.GaleRendHitboxEnd : 0.150f;

        if (rb != null)
        {
            float nextX = rb.linearVelocity.x * decel;
            if (Mathf.Abs(nextX) < 0.01f) nextX = 0f;
            rb.linearVelocity = new Vector2(nextX, 0f);
        }

        if (!hitboxWindowEnded)
        {
            if (elapsed <= hitboxEnd)
            {
                EvaluateStrike();
            }
            else
            {
                hitboxWindowEnded = true;
            }
        }
    }

    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        elapsed += Time.deltaTime;

        float shakeDelay = player.bladeArts != null ? player.bladeArts.GaleRendShakeDelay : 0.15f;
        if (!shakePublished && elapsed >= shakeDelay)
        {
            shakePublished = true;
            EventBus.Publish(new CameraShakeEvent(CameraShakeCue.EnemyKill));
        }

        float totalDuration = player.bladeArts != null ? player.bladeArts.GaleRendDuration : 0.25f;
        if (triggerCalled || elapsed >= totalDuration)
        {
            if (player.groundDetected)
            {
                stateMachine.ChangeState(player.moveInput.x != 0f
                    ? (EntityState)player.runState
                    : player.idleState);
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

        hitboxWindowEnded = true;
        hitEnemies.Clear();
        hitBreakables.Clear();
        player.bladeSlash?.ClearAttackBuffer();

        if (rb != null)
        {
            rb.gravityScale = player.defaultGravityScale;
            rb.linearVelocity = Vector2.zero;
        }
    }

    private void EvaluateStrike()
    {
        if (player.bladeArts == null) return;

        Vector2 offset = player.bladeArts.GaleRendBoxOffset;
        Vector2 center = (Vector2)player.transform.position + new Vector2(offset.x * player.facingDir, offset.y);
        player.bladeArts.EvaluateHitbox(
            center,
            player.bladeArts.GaleRendBoxSize,
            player.bladeArts.GaleRendMultiplier,
            BreakAttackSource.NailArtDash,
            new Vector2(player.facingDir, 0f),
            hitEnemies,
            hitBreakables,
            player.bladeArts.GaleRendKnockbackMult);
    }
}
