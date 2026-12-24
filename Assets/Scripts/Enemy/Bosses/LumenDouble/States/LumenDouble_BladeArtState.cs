using UnityEngine;

public class LumenDouble_BladeArtState : EnemyState
{
    private enum Phase { Charge, Active, Recover }

    private readonly Boss_LumenDouble boss;
    private LumenDoubleBladeArt art = LumenDoubleBladeArt.DashSlash;
    private Phase phase;
    private float elapsed;
    private EnemyMeleeHitbox activeHitbox;
    private string activeAnim = "dashSlash";

    private const float ChargeTime = 0.42f;
    private const float ActiveTime = 0.30f;
    private const float CycloneActiveTime = 0.55f;
    private const float RecoverTime = 0.22f;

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
        boss.SetAnimBoolSafe("cycloneSlash", false);
        if (boss.NailArtChargeObj != null) boss.NailArtChargeObj.SetActive(false);
        activeHitbox?.Deactivate();
        base.Exit();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (rb == null) return;

        if (phase == Phase.Active && art == LumenDoubleBladeArt.DashSlash)
        {
            float spd = boss.Profile != null ? boss.Profile.dashSpeed * 1.15f : 28f;
            float vx = boss.facingDir * spd;
            if (boss.UseArenaBounds && boss.ArenaBounds.IsResolved)
            {
                if (boss.transform.position.x <= boss.ArenaBounds.MinX + 0.5f && vx < 0f) vx = 0f;
                if (boss.transform.position.x >= boss.ArenaBounds.MaxX - 0.5f && vx > 0f) vx = 0f;
            }
            rb.linearVelocity = new Vector2(vx, 0f);
        }
        else if (phase == Phase.Charge)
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
            phase = Phase.Active;
            elapsed = 0f;
            boss.SetAnimBoolSafe("nailArtCharge", false);
            if (boss.NailArtChargeObj != null) boss.NailArtChargeObj.SetActive(false);
            boss.FaceTarget();

            switch (art)
            {
                case LumenDoubleBladeArt.CycloneSlash:
                    activeAnim = "cycloneSlash";
                    activeHitbox = boss.CycloneSlashHitbox;
                    break;
                case LumenDoubleBladeArt.GreatSlash:
                    activeAnim = "greatSlash";
                    activeHitbox = boss.GreatSlashHitbox;
                    break;
                case LumenDoubleBladeArt.DashSlash:
                default:
                    activeAnim = "dashSlash";
                    activeHitbox = boss.DashSlashHitbox;
                    break;
            }

            boss.SetAnimBoolSafe(activeAnim, true);
            float dmg = boss.Profile != null ? boss.Profile.bladeArtDamage : 1f;
            activeHitbox?.Activate(dmg);
            if (boss.Profile != null) boss.PlayCue(boss.Profile.bladeArtReleaseCue);
        }
        else if (phase == Phase.Active)
        {
            float dur = art == LumenDoubleBladeArt.CycloneSlash ? CycloneActiveTime : ActiveTime;
            if (elapsed >= dur)
            {
                phase = Phase.Recover;
                elapsed = 0f;
                activeHitbox?.Deactivate();
                if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            }
        }
        else if (phase == Phase.Recover && elapsed >= RecoverTime)
        {
            stateMachine.ChangeState(boss.NeutralState);
        }
    }
}
