using UnityEngine;

public class LumenDouble_DeathState : Enemy_DeadState
{
    private readonly Boss_LumenDouble boss;

    public LumenDouble_DeathState(Boss_LumenDouble boss, StateMachine stateMachine, string animBoolName)
        : base(boss, stateMachine, animBoolName)
    {
        this.boss = boss;
    }

    public override void Enter()
    {
        boss.DeactivateAllHitboxes();
        boss.DeactivateAllChildVfx();
        boss.SetChallengeStandby(true);
        base.Enter();
    }
}
