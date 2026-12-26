using UnityEngine;

public class LumenDouble_ChallengeIdleState : EnemyState
{
    private readonly Boss_LumenDouble boss;

    public LumenDouble_ChallengeIdleState(Boss_LumenDouble boss, StateMachine stateMachine, string animBoolName)
        : base(boss, stateMachine, animBoolName)
    {
        this.boss = boss;
    }

    public override void Enter()
    {
        boss.SetExclusiveAnimBool("idle");
        boss.SetChallengeStandby(true);
        boss.DeactivateAllHitboxes();
        boss.DeactivateAllChildVfx();
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    public override void Update()
    {
        base.Update();
        if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }
}
