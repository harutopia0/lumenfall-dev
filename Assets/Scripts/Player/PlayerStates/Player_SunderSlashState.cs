using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Executes Sunder Slash (Great Slash): heavy forward lunge burst + wind-up + wide 2.5x damage arc
/// matching export_alt G Slash & Great Slash Control Collider.
/// </summary>
public class Player_SunderSlashState : PlayerState
{
    private readonly HashSet<IDamageable> hitEnemies = new HashSet<IDamageable>();
    private readonly HashSet<IBreakable> hitBreakables = new HashSet<IBreakable>();

    private float elapsed;
    private bool hitboxWindowEnded;
    private bool shakePublished;

    public override bool CanGaleStepDuringState => false;

    public Player_SunderSlashState(Player player, StateMachine stateMachine, string animBoolName)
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
            rb.linearVelocity = Vector2.zero;
        }

        player.bladeSlash?.ClearAttackBuffer();
        player.bladeArts?.PlaySunderSlashVfx(player.facingDir);
        player.bladeArts?.PlaySharpFlash();
        player.bladeArts?.PlaySunderSlashAudio();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        float hitboxDelay = player.bladeArts != null ? player.bladeArts.SunderSlashHitboxDelay : 0.117f;
        float hitboxEnd = player.bladeArts != null ? player.bladeArts.SunderSlashHitboxEnd : 0.300f;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }

        if (!hitboxWindowEnded)
        {
            if (elapsed >= hitboxDelay && elapsed <= hitboxEnd)
            {
                EvaluateStrike();
            }
            else if (elapsed > hitboxEnd)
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

        float shakeDelay = player.bladeArts != null ? player.bladeArts.SunderSlashShakeDelay : 0.15f;
        if (!shakePublished && elapsed >= shakeDelay)
        {
            shakePublished = true;
            EventBus.Publish(new CameraShakeEvent(CameraShakeCue.EnemyKill));
        }

        float totalDuration = player.bladeArts != null ? player.bladeArts.SunderSlashDuration : 0.40f;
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

        Vector2 offset = player.bladeArts.SunderSlashBoxOffset;
        Vector2 center = (Vector2)player.transform.position + new Vector2(offset.x * player.facingDir, offset.y);
        player.bladeArts.EvaluateHitbox(
            center,
            player.bladeArts.SunderSlashBoxSize,
            player.bladeArts.SunderSlashMultiplier,
            BreakAttackSource.NailArtGreat,
            new Vector2(player.facingDir, 0f),
            hitEnemies,
            hitBreakables,
            player.bladeArts.SunderSlashKnockbackMult);
    }
}
