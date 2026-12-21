using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Executes Gale Rend (Dash Slash): forward dash-momentum cleave with extended horizontal reach matching export_alt Dash Slash.
/// </summary>
public class Player_GaleRendState : PlayerState
{
    private readonly HashSet<IDamageable> hitEnemies = new HashSet<IDamageable>();
    private readonly HashSet<IBreakable> hitBreakables = new HashSet<IBreakable>();

    private float elapsed;
    private float originalGravityScale;
    private bool hitboxWindowActive;

    public override bool CanGaleStepDuringState => false;

    public Player_GaleRendState(Player player, StateMachine stateMachine, string animBoolName)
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
            float speed = player.bladeArts != null ? player.bladeArts.GaleRendBurstSpeed : 20f;
            rb.linearVelocity = new Vector2(player.facingDir * speed, 0f);
        }

        player.bladeArts?.SetGaleRendVfx(true);
        player.bladeArts?.PlaySunderSlashAudio();
        EventBus.Publish(new CameraShakeEvent(CameraShakeCue.Average));

        EvaluateStrike();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        float burstDuration = player.bladeArts != null ? player.bladeArts.GaleRendBurstDuration : 0.10f;
        float decel = player.bladeArts != null ? player.bladeArts.GaleRendDecelX : 0.75f;

        if (rb != null)
        {
            if (elapsed < burstDuration)
            {
                float speed = player.bladeArts != null ? player.bladeArts.GaleRendBurstSpeed : 20f;
                rb.linearVelocity = new Vector2(player.facingDir * speed, 0f);
            }
            else
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x * decel, 0f);
            }
        }

        if (hitboxWindowActive && elapsed <= 0.18f)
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
        float totalDuration = player.bladeArts != null ? player.bladeArts.GaleRendDuration : 0.34f;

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
        player.bladeArts?.SetGaleRendVfx(false);

        if (rb != null)
        {
            rb.gravityScale = originalGravityScale;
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
            hitBreakables);
    }
}
