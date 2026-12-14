using UnityEngine;

/// <summary>
/// Teleport/warp state for <see cref="Boss_RingfallElder"/> when the player closes in.
/// </summary>
public class RingfallElder_WarpState : EnemyState
{
    private readonly Boss_RingfallElder boss;
    private int phase; // 0 = vanished, 1 = reappearing
    private float timer;

    public RingfallElder_WarpState(Boss_RingfallElder boss, StateMachine stateMachine, string animBoolName)
        : base(boss, stateMachine, animBoolName)
    {
        this.boss = boss;
    }

    public override void Enter()
    {
        base.Enter();
        phase = 0;
        timer = boss.WarpOutDuration;
        boss.SetInvulnerable(true);
        boss.SetBodyVisible(false);
        boss.EnemyAudio?.SetMovementLoop(false);
        boss.SpawnWarpVfx();
        boss.PlayWarpSfx();
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }

    public override void Exit()
    {
        base.Exit();
        boss.SetInvulnerable(false);
        boss.SetBodyVisible(true);
    }

    public override void Update()
    {
        base.Update();
        timer -= Time.deltaTime;
        if (phase == 0 && timer <= 0f)
        {
            phase = 1;
            timer = boss.WarpInDuration;
            Vector2 dest = boss.PickOppositeAnchorPoint();
            float midX = boss.ArenaBounds.IsResolved ? (boss.ArenaBounds.MinX + boss.ArenaBounds.MaxX) * 0.5f : boss.transform.position.x;
            boss.SweepingLeft = dest.x >= midX;
            boss.transform.position = new Vector3(dest.x, dest.y, boss.transform.position.z);
            if (rb != null) rb.position = boss.transform.position;
            boss.SetBodyVisible(true);
            boss.SetInvulnerable(false);
            boss.SetExclusiveAnimBool("idle");
            boss.EnemyAudio?.SetMovementLoop(true);
            boss.SpawnWarpVfx();
            boss.PlayWarpSfx();
        }
        else if (phase == 1 && timer <= 0f)
        {
            stateMachine.ChangeState(boss.HoverState);
        }
    }
}
