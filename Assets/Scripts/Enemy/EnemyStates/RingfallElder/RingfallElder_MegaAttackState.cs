using UnityEngine;

/// <summary>
/// Forced Mega Attack for <see cref="Boss_RingfallElder"/> (export_alt Mega Warp Out -> M1..M9 -> Warp In).
/// Vanishes offscreen and drops inward-closing ring pairs every <c>megaPause = 0.3 s</c>.
/// </summary>
public class RingfallElder_MegaAttackState : EnemyState
{
    private readonly Boss_RingfallElder boss;
    private int stepIndex;
    private float stepTimer;
    private int phase; // 0 = antic, 1 = vanished dropping rings, 2 = reappear idle

    public RingfallElder_MegaAttackState(Boss_RingfallElder boss, StateMachine stateMachine, string animBoolName)
        : base(boss, stateMachine, animBoolName)
    {
        this.boss = boss;
    }

    public override void Enter()
    {
        base.Enter();
        stepIndex = 0;
        phase = 0;
        stepTimer = 0.2f;
        boss.SetExclusiveAnimBool("attackAntic");
        boss.PlayAttackSfx();
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }

    public override void Exit()
    {
        base.Exit();
        boss.SetInvulnerable(false);
        boss.SetBodyVisible(true);
        boss.ClearAllAnimBools();
    }

    public override void Update()
    {
        base.Update();
        stepTimer -= Time.deltaTime;
        if (stepTimer > 0f) return;

        if (phase == 0)
        {
            phase = 1;
            stepTimer = 0.25f;
            boss.SetInvulnerable(true);
            boss.SetBodyVisible(false);
            boss.EnemyAudio?.SetMovementLoop(false);
            boss.SpawnWarpVfx();
            boss.PlayWarpSfx();
        }
        else if (phase == 1)
        {
            if (stepIndex < boss.MegaSteps)
            {
                boss.SpawnMegaRingPair(stepIndex);
                stepIndex++;
                stepTimer = boss.MegaPause;
            }
            else
            {
                phase = 2;
                stepTimer = 0.65f;
                Vector2 dest = boss.PickMegaReappearAnchorPoint();
                boss.transform.position = new Vector3(dest.x, dest.y, boss.transform.position.z);
                if (rb != null) rb.position = boss.transform.position;
                boss.SetBodyVisible(true);
                boss.SetInvulnerable(false);
                boss.SetExclusiveAnimBool("idle");
                boss.EnemyAudio?.SetMovementLoop(true);
                boss.SpawnWarpVfx();
                boss.PlayWarpSfx();
            }
        }
        else
        {
            stateMachine.ChangeState(boss.HoverState);
        }
    }
}
