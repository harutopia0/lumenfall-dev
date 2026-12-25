using UnityEngine;

public class LumenDouble_SuperDashState : EnemyState
{
    private enum Phase { Charge, Dash, End }

    private readonly Boss_LumenDouble boss;
    private Phase phase;
    private float elapsed;
    private int dashDir = 1;

    public LumenDouble_SuperDashState(Boss_LumenDouble boss, StateMachine stateMachine, string animBoolName)
        : base(boss, stateMachine, animBoolName)
    {
        this.boss = boss;
    }

    public override void Enter()
    {
        phase = Phase.Charge;
        elapsed = 0f;
        boss.FaceTarget();
        dashDir = boss.facingDir >= 0 ? 1 : -1;
        boss.SetAnimBoolSafe("superDashCharge", true);
        if (boss.SuperDashChargeObj != null) boss.SuperDashChargeObj.SetActive(true);
        if (boss.Profile != null) boss.PlayCue(boss.Profile.superDashChargeCue);
    }

    public override void Exit()
    {
        boss.SetAnimBoolSafe("superDashCharge", false);
        boss.SetAnimBoolSafe("superDash", false);
        boss.SetAnimBoolSafe("superDashEnd", false);
        if (boss.SuperDashChargeObj != null) boss.SuperDashChargeObj.SetActive(false);
        if (boss.SuperDashTrailObj != null) boss.SuperDashTrailObj.SetActive(false);
        boss.SuperDashHitbox?.Deactivate();
        if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        base.Exit();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (rb == null) return;

        if (phase == Phase.Dash)
        {
            float spd = boss.Profile != null ? boss.Profile.superDashSpeed : 28f;
            rb.linearVelocity = new Vector2(dashDir * spd, 0f);
        }
        else
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }
    }

    public override void Update()
    {
        elapsed += Time.deltaTime;
        base.Update();
        LumenDoubleProfileSO p = boss.Profile;
        float chargeDur = p != null ? p.superDashChargeTime : 0.65f;

        if (phase == Phase.Charge && elapsed >= chargeDur)
        {
            phase = Phase.Dash;
            elapsed = 0f;
            boss.SetAnimBoolSafe("superDashCharge", false);
            boss.SetAnimBoolSafe("superDash", true);
            if (boss.SuperDashChargeObj != null) boss.SuperDashChargeObj.SetActive(false);
            if (boss.SuperDashTrailObj != null) boss.SuperDashTrailObj.SetActive(true);

            float dmg = p != null ? p.superDashDamage : 1f;
            boss.SuperDashHitbox?.Activate(dmg);
            if (p != null)
            {
                boss.PlayCue(p.superDashBurstCue);
                if (p.superDashBurstPrefab != null)
                {
                    boss.SpawnDirectionalVfx(p.superDashBurstPrefab, new Vector3(0f, 0f, -0.0005f));
                }
            }
        }
        else if (phase == Phase.Dash)
        {
            bool hitArenaEdge = boss.UseArenaBounds && boss.ArenaBounds.IsResolved
                && ((dashDir < 0 && boss.transform.position.x <= boss.ArenaBounds.MinX + 0.6f)
                    || (dashDir > 0 && boss.transform.position.x >= boss.ArenaBounds.MaxX - 0.6f));

            if (boss.wallDetected || hitArenaEdge || elapsed >= 1.1f)
            {
                phase = Phase.End;
                elapsed = 0f;
                boss.SetAnimBoolSafe("superDash", false);
                boss.SetAnimBoolSafe("superDashEnd", true);
                if (boss.SuperDashTrailObj != null) boss.SuperDashTrailObj.SetActive(false);
                boss.SuperDashHitbox?.Deactivate();
                if (rb != null) rb.linearVelocity = Vector2.zero;
                if (p != null && p.superDashTrailEndPrefab != null)
                {
                    boss.SpawnDirectionalVfx(p.superDashTrailEndPrefab, new Vector3(0f, 0f, -0.0001f));
                }
            }
        }
        else if (phase == Phase.End && elapsed >= 0.25f)
        {
            stateMachine.ChangeState(boss.NeutralState);
        }
    }
}
