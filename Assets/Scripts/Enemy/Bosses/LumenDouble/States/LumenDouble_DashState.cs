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
    private bool shouldDashAway;
    private Boss_LumenDouble.LumenDoubleComboFollowUp pendingFollowUp;

    private const float DashToIdleDuration = 0.14f;

    public LumenDouble_DashState(Boss_LumenDouble boss, StateMachine stateMachine, string animBoolName)
        : base(boss, stateMachine, animBoolName)
    {
        this.boss = boss;
    }

    public void Prepare(bool dashAway = false, Boss_LumenDouble.LumenDoubleComboFollowUp followUp = Boss_LumenDouble.LumenDoubleComboFollowUp.None)
    {
        shouldDashAway = dashAway;
        pendingFollowUp = followUp;
    }

    public override void Enter()
    {
        phase = Phase.Dash;
        elapsed = 0f;
        LumenDoubleProfileSO p = boss.Profile;
        dashDuration = p != null ? p.dashDuration : 0.22f;
        dashSpeed = p != null ? p.dashSpeed : 22f;

        if (shouldDashAway)
        {
            Transform target = boss.ResolveTarget();
            if (target != null)
            {
                float dx = target.position.x - boss.transform.position.x;
                boss.FaceDirection(dx >= 0f ? -1 : 1);
            }
        }
        else
        {
            // Face target BEFORE spawning directional dash VFX so VFX orientation always matches dash direction
            boss.FaceTarget(0.08f);
        }
        dashDir = boss.facingDir >= 0 ? 1 : -1;

        isShadowDash = p != null && p.allowShadowDash && Time.time >= boss.ShadowDashReadyTime;
        if (isShadowDash)
        {
            boss.ShadowDashReadyTime = Time.time + p.shadowDashCooldown;
            boss.SetShadowDashInvulnerable(true);
            boss.SetExclusiveAnimBool("shadowDash");
            boss.PlayCue(p.shadowDashCue.IsValid ? p.shadowDashCue : p.dashCue);
            if (p.shadowDashEffectPrefab != null)
            {
                boss.SpawnDirectionalVfx(p.shadowDashEffectPrefab, new Vector3(-1.1f, -0.58f, 0.00101f));
            }
            boss.SetUmbralVeilParticles(true);
        }
        else
        {
            boss.SetExclusiveAnimBool("dash");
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
        shouldDashAway = false;
        boss.ClearAllAnimBools();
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
            if (pendingFollowUp != Boss_LumenDouble.LumenDoubleComboFollowUp.None)
            {
                boss.QueuedFollowUp = pendingFollowUp;
                pendingFollowUp = Boss_LumenDouble.LumenDoubleComboFollowUp.None;
                if (boss.TryConsumeQueuedFollowUp()) return;
            }

            if (boss.groundDetected && !isShadowDash)
            {
                phase = Phase.ToIdle;
                elapsed = 0f;
                boss.SetExclusiveAnimBool("dashToIdle");
            }
            else
            {
                stateMachine.ChangeState(boss.NeutralState);
            }
        }
        else if (phase == Phase.ToIdle && elapsed >= DashToIdleDuration)
        {
            if (boss.TryConsumeQueuedFollowUp()) return;
            stateMachine.ChangeState(boss.NeutralState);
        }
    }
}
