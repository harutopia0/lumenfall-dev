using UnityEngine;

public class LumenDouble_BladeArtState : EnemyState
{
    private enum Phase { Charge, Start, Active, End, Recover }

    private readonly Boss_LumenDouble boss;
    private LumenDoubleBladeArt art = LumenDoubleBladeArt.DashSlash;
    private Phase phase;
    private float elapsed;
    private EnemyMeleeHitbox activeHitbox;

    private const float ChargeTime = 0.55f;
    private const float CycloneStartTime = 0.10f;
    private const float ActiveTime = 0.28f;
    private const float CycloneActiveTime = 0.55f;
    private const float CycloneEndTime = 0.12f;
    private const float RecoverTime = 0.24f;

    public LumenDouble_BladeArtState(Boss_LumenDouble boss, StateMachine stateMachine, string animBoolName)
        : base(boss, stateMachine, animBoolName)
    {
        this.boss = boss;
    }

    public void Prepare(LumenDoubleBladeArt bladeArt)
    {
        art = bladeArt;
    }

    public override void Enter()
    {
        phase = Phase.Charge;
        elapsed = 0f;
        boss.FaceTarget();
        boss.SetAnimBoolSafe("nailArtCharge", true);
        if (boss.NailArtChargeObj != null) boss.NailArtChargeObj.SetActive(true);
        if (boss.Profile != null) boss.PlayCue(boss.Profile.bladeArtChargeCue);
    }

    public override void Exit()
    {
        boss.SetAnimBoolSafe("nailArtCharge", false);
        boss.SetAnimBoolSafe("dashSlash", false);
        boss.SetAnimBoolSafe("greatSlash", false);
        boss.SetAnimBoolSafe("cycloneStart", false);
        boss.SetAnimBoolSafe("cycloneSlash", false);
        boss.SetAnimBoolSafe("cycloneEnd", false);
        if (boss.NailArtChargeObj != null) boss.NailArtChargeObj.SetActive(false);
        if (boss.GaleRendVfxObj != null) boss.GaleRendVfxObj.SetActive(false);
        if (boss.SunderSlashVfxObj != null) boss.SunderSlashVfxObj.SetActive(false);
        if (boss.TempestWhirlVfxObj != null) boss.TempestWhirlVfxObj.SetActive(false);
        activeHitbox?.Deactivate();
        base.Exit();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (rb == null) return;

        if (phase == Phase.Active && art == LumenDoubleBladeArt.DashSlash)
        {
            float spd = boss.Profile != null ? boss.Profile.dashSpeed * 1.15f : 26f;
            float vx = boss.facingDir * spd;
            if (boss.UseArenaBounds && boss.ArenaBounds.IsResolved)
            {
                if (boss.transform.position.x <= boss.ArenaBounds.MinX + 0.5f && vx < 0f) vx = 0f;
                if (boss.transform.position.x >= boss.ArenaBounds.MaxX - 0.5f && vx > 0f) vx = 0f;
            }
            rb.linearVelocity = new Vector2(vx, 0f);
        }
        else if (phase == Phase.Charge || phase == Phase.Start)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }
    }

    public override void Update()
    {
        elapsed += Time.deltaTime;
        base.Update();

        if (phase == Phase.Charge && elapsed >= ChargeTime)
        {
            elapsed = 0f;
            boss.SetAnimBoolSafe("nailArtCharge", false);
            if (boss.NailArtChargeObj != null) boss.NailArtChargeObj.SetActive(false);
            boss.FaceTarget();

            if (art == LumenDoubleBladeArt.CycloneSlash)
            {
                phase = Phase.Start;
                boss.SetAnimBoolSafe("cycloneStart", true);
            }
            else
            {
                BeginActiveArt();
            }
        }
        else if (phase == Phase.Start && elapsed >= CycloneStartTime)
        {
            boss.SetAnimBoolSafe("cycloneStart", false);
            BeginActiveArt();
        }
        else if (phase == Phase.Active)
        {
            float dur = art == LumenDoubleBladeArt.CycloneSlash ? CycloneActiveTime : ActiveTime;
            if (elapsed >= dur)
            {
                elapsed = 0f;
                activeHitbox?.Deactivate();
                if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

                if (art == LumenDoubleBladeArt.CycloneSlash)
                {
                    phase = Phase.End;
                    boss.SetAnimBoolSafe("cycloneSlash", false);
                    boss.SetAnimBoolSafe("cycloneEnd", true);
                    if (boss.TempestWhirlVfxObj != null) boss.TempestWhirlVfxObj.SetActive(false);
                }
                else
                {
                    phase = Phase.Recover;
                }
            }
        }
        else if (phase == Phase.End && elapsed >= CycloneEndTime)
        {
            phase = Phase.Recover;
            elapsed = 0f;
            boss.SetAnimBoolSafe("cycloneEnd", false);
        }
        else if (phase == Phase.Recover && elapsed >= RecoverTime)
        {
            stateMachine.ChangeState(boss.NeutralState);
        }
    }

    private void BeginActiveArt()
    {
        phase = Phase.Active;
        elapsed = 0f;

        switch (art)
        {
            case LumenDoubleBladeArt.CycloneSlash:
                boss.SetAnimBoolSafe("cycloneSlash", true);
                activeHitbox = boss.CycloneSlashHitbox;
                if (boss.TempestWhirlVfxObj != null) boss.TempestWhirlVfxObj.SetActive(true);
                break;
            case LumenDoubleBladeArt.GreatSlash:
                boss.SetAnimBoolSafe("greatSlash", true);
                activeHitbox = boss.GreatSlashHitbox;
                if (boss.SunderSlashVfxObj != null) boss.SunderSlashVfxObj.SetActive(true);
                break;
            case LumenDoubleBladeArt.DashSlash:
            default:
                boss.SetAnimBoolSafe("dashSlash", true);
                activeHitbox = boss.DashSlashHitbox;
                if (boss.GaleRendVfxObj != null) boss.GaleRendVfxObj.SetActive(true);
                break;
        }

        float dmg = boss.Profile != null ? boss.Profile.bladeArtDamage : 1f;
        activeHitbox?.Activate(dmg);
        if (boss.Profile != null) boss.PlayCue(boss.Profile.bladeArtReleaseCue);
    }
}
