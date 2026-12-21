using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Executes Sunder Slash (Great Slash): heavy forward lunge burst + wide 2.5x damage arc matching export_alt G Slash.
/// </summary>
public class Player_SunderSlashState : PlayerState
{
    private readonly HashSet<IDamageable> hitEnemies = new HashSet<IDamageable>();
    private readonly HashSet<IBreakable> hitBreakables = new HashSet<IBreakable>();

    private float elapsed;
    private float originalGravityScale;
    private bool hitboxWindowActive;

    public override bool CanGaleStepDuringState => false;

    public Player_SunderSlashState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        elapsed = 0f;
        hitboxWindowActive = true;
        hitEnemies.Clear();
        hitBreakables.Clear();

        originalGravityScale = rb != null ? rb.gravityScale : player.defaultGravityScale;
        if (rb != null)
        {
            rb.gravityScale = 0f;
            float speed = player.bladeArts != null ? player.bladeArts.SunderSlashBurstSpeed : 25f;
            rb.linearVelocity = new Vector2(player.facingDir * speed, 0f);
        }

        player.bladeArts?.SetSunderSlashVfx(true);
        player.bladeArts?.PlaySunderSlashAudio();
        EventBus.Publish(new CameraShakeEvent(CameraShakeCue.Average));

        EvaluateStrike();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        float burstDuration = player.bladeArts != null ? player.bladeArts.SunderSlashBurstDuration : 0.075f;
        if (rb != null)
        {
            if (elapsed < burstDuration)
            {
                float speed = player.bladeArts != null ? player.bladeArts.SunderSlashBurstSpeed : 25f;
                rb.linearVelocity = new Vector2(player.facingDir * speed, 0f);
            }
            else
            {
                rb.linearVelocity = Vector2.zero;
            }
        }

        if (hitboxWindowActive && elapsed <= 0.16f)
        {
            EvaluateStrike();
        }
        else
        {
            hitboxWindowActive = false;
        }
    }

    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        elapsed += Time.deltaTime;
        float totalDuration = player.bladeArts != null ? player.bladeArts.SunderSlashDuration : 0.36f;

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

        hitboxWindowActive = false;
        hitEnemies.Clear();
        hitBreakables.Clear();
        player.bladeArts?.SetSunderSlashVfx(false);

        if (rb != null)
        {
            rb.gravityScale = originalGravityScale;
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
            hitBreakables);
    }
}
