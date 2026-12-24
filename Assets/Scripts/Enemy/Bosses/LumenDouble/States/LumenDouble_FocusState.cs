using UnityEngine;

public class LumenDouble_FocusState : EnemyState
{
    private enum Phase { Charging, Complete }

    private readonly Boss_LumenDouble boss;
    private Phase phase;
    private float elapsed;
    private bool interrupted;

    public LumenDouble_FocusState(Boss_LumenDouble boss, StateMachine stateMachine, string animBoolName)
        : base(boss, stateMachine, animBoolName)
    {
        this.boss = boss;
    }

    public void InterruptByDamage()
    {
        if (interrupted || phase == Phase.Complete) return;
        interrupted = true;
        stateMachine.ChangeState(boss.NeutralState);
    }

    public override void Enter()
    {
        phase = Phase.Charging;
        elapsed = 0f;
        interrupted = false;
        boss.SetAnimBoolSafe("focus", true);
        if (boss.FocusChargeObj != null) boss.FocusChargeObj.SetActive(true);
        if (boss.Profile != null) boss.PlayCue(boss.Profile.focusCue);
        if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    public override void Exit()
    {
        boss.SetAnimBoolSafe("focus", false);
        boss.SetAnimBoolSafe("focusGet", false);
        boss.SetAnimBoolSafe("focusEnd", false);
        if (boss.FocusChargeObj != null) boss.FocusChargeObj.SetActive(false);
        base.Exit();
    }

    public override void Update()
    {
        if (interrupted) return;
        elapsed += Time.deltaTime;
        base.Update();

        LumenDoubleProfileSO p = boss.Profile;
        float chargeDur = p != null ? p.focusChargeDuration : 1.15f;

        if (phase == Phase.Charging && elapsed >= chargeDur)
        {
            phase = Phase.Complete;
            elapsed = 0f;
            boss.SetAnimBoolSafe("focus", false);
            boss.SetAnimBoolSafe("focusGet", true);
            if (boss.FocusChargeObj != null) boss.FocusChargeObj.SetActive(false);

            float healAmt = p != null ? p.focusHealAmount : 25f;
            boss.Health?.Heal(healAmt);
            boss.FocusHealsUsed++;

            if (p != null && p.focusBurstPrefab != null)
            {
                boss.SpawnPooledVfx(p.focusBurstPrefab, boss.transform.position, false, -0.02f);
            }
        }
        else if (phase == Phase.Complete && elapsed >= 0.30f)
        {
            stateMachine.ChangeState(boss.NeutralState);
        }
    }
}
