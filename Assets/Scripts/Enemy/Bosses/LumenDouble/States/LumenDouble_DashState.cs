using UnityEngine;

public class LumenDouble_DashState : EnemyState
{
    private enum Phase { Dash, ToIdle }

    private readonly Boss_LumenDouble boss;
    private Phase phase;
    private float elapsed;
    private float dashDuration;
    private float dashSpeed;
    private int dashDir = 1;
    private bool isShadowDash;

    private const float DashToIdleDuration = 0.14f;

    public LumenDouble_DashState(Boss_LumenDouble boss, StateMachine stateMachine, string animBoolName)
        : base(boss, stateMachine, animBoolName)
    {
        this.boss = boss;
    }

    public override void Enter()
    {
        phase = Phase.Dash;
        elapsed = 0f;
        LumenDoubleProfileSO p = boss.Profile;
        dashDuration = p != null ? p.dashDuration : 0.22f;
        dashSpeed = p != null ? p.dashSpeed : 22f;

        // Face target BEFORE spawning directional dash VFX so VFX orientation always matches dash direction
        boss.FaceTarget();
        dashDir = boss.facingDir >= 0 ? 1 : -1;

        isShadowDash = p != null && p.allowShadowDash && Time.time >= boss.ShadowDashReadyTime;
        if (isShadowDash)
        {
            boss.ShadowDashReadyTime = Time.time + p.shadowDashCooldown;
            boss.SetShadowDashInvulnerable(true);
            boss.SetAnimBoolSafe("shadowDash", true);
            boss.PlayCue(p.shadowDashCue.IsValid ? p.shadowDashCue : p.dashCue);
            if (p.shadowDashEffectPrefab != null)
            {
                boss.SpawnDirectionalVfx(p.shadowDashEffectPrefab, new Vector3(-1.1f, -0.58f, 0.00101f));
            }
            boss.SetUmbralVeilParticles(true);
        }
        else
        {
            boss.SetAnimBoolSafe("dash", true);
            if (p != null)
            {
                boss.PlayCue(p.dashCue);
                if (p.dashEffectPrefab != null)
                {
                    boss.SpawnDirectionalVfx(p.dashEffectPrefab, new Vector3(-4.11f, -0.55f, -0.0001f));
                }
                if (boss.groundDetected && p.dashPuffPrefab != null)
                {
                    Vector3 puffPos = boss.GetFeetPosition() + new Vector3(0f, 0f, 0.01f);
                    GameObject puff = boss.SpawnWorldVfx(p.dashPuffPrefab, puffPos);
                    if (puff != null)
                    {
                        Vector3 ps = p.dashPuffPrefab.transform.localScale;
                        puff.transform.localScale = new Vector3(-dashDir * Mathf.Abs(ps.x), ps.y, ps.z);
                    }
                }
            }
        }
    }

    public override void Exit()
    {
        boss.SetAnimBoolSafe("dash", false);
        boss.SetAnimBoolSafe("dashToIdle", false);
        boss.SetAnimBoolSafe("shadowDash", false);
        if (isShadowDash)
        {
            boss.SetShadowDashInvulnerable(false);
            boss.SetUmbralVeilParticles(false);
        }
        if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        base.Exit();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (rb == null) return;

        if (phase == Phase.Dash)
        {
            float vx = dashDir * dashSpeed;
            if (boss.UseArenaBounds && boss.ArenaBounds.IsResolved)
            {
                if (boss.transform.position.x <= boss.ArenaBounds.MinX + 0.4f && vx < 0f) vx = 0f;
                if (boss.transform.position.x >= boss.ArenaBounds.MaxX - 0.4f && vx > 0f) vx = 0f;
            }
            rb.linearVelocity = new Vector2(vx, 0f);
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

        if (phase == Phase.Dash && elapsed >= dashDuration)
        {
            if (boss.groundDetected && !isShadowDash)
            {
                phase = Phase.ToIdle;
                elapsed = 0f;
                boss.SetAnimBoolSafe("dash", false);
                boss.SetAnimBoolSafe("dashToIdle", true);
            }
            else
            {
                stateMachine.ChangeState(boss.NeutralState);
            }
        }
        else if (phase == Phase.ToIdle && elapsed >= DashToIdleDuration)
        {
            stateMachine.ChangeState(boss.NeutralState);
        }
    }
}
