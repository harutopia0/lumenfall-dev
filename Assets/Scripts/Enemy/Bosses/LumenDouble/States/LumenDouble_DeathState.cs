using UnityEngine;

public class LumenDouble_DeathState : Enemy_DeadState
{
    private readonly Boss_LumenDouble boss;
    private float elapsed;
    private bool dissolved;

    public LumenDouble_DeathState(Boss_LumenDouble boss, StateMachine stateMachine, string animBoolName)
        : base(boss, stateMachine, animBoolName)
    {
        this.boss = boss;
    }

    public override void Enter()
    {
        // Skip base.Enter() corpse-launch logic so Boss doesn't bounce & freeze on last death frame
        stateMachine.SwitchOffStateMachine();
        boss.DeactivateAllHitboxes();
        boss.DeactivateAllChildVfx();
        boss.SetChallengeStandby(true);
        boss.SetBodyVisible(true);
        boss.SetAnimBoolSafe("death", true);

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.zero;
        }

        if (boss.DeathCrackVfxPrefab != null)
        {
            boss.SpawnPooledVfx(boss.DeathCrackVfxPrefab, boss.transform.position, false, -0.01f);
        }
        boss.EnemyAudio?.PlayDeath();

        elapsed = 0f;
        dissolved = false;
    }

    public override void PhysicsUpdate()
    {
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }

    public override void Update()
    {
        if (dissolved) return;

        elapsed += Time.deltaTime;
        if (elapsed >= boss.DeathAnimDuration)
        {
            dissolved = true;
            boss.FinishDeathDissolve();
        }
    }
}
