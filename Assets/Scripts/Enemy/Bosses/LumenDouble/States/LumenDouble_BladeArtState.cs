using UnityEngine;

public class LumenDouble_BladeArtState : EnemyState
{
    private enum Phase { Charge, Start, Active, End, Recover }

    private static readonly int EndingHash = Animator.StringToHash("ending");

    private readonly Boss_LumenDouble boss;
    private LumenDoubleBladeArt art = LumenDoubleBladeArt.DashSlash;
    private Phase phase;
    private float elapsed;
    private float flashTimer;
    private bool readyShown;
    private bool hitboxActivated;
    private bool hitboxDeactivated;
    private EnemyMeleeHitbox activeHitbox;

    private const float ChargeTime = 0.55f;
    private const float ReadySwitchTime = 0.38f;
    private const float CycloneStartTime = 0.10f;
    private const float SunderHitboxDelay = 0.117f;
    private const float SunderHitboxEnd = 0.300f;
    private const float SunderTotalDuration = 0.40f;
    private const float GaleRendHitboxEnd = 0.150f;
    private const float GaleRendTotalDuration = 0.25f;
    private const float CycloneActiveTime = 0.55f;
    private const float CycloneEndTime = 0.10f;
    private const float RecoverTime = 0.16f;
    private const float SharpFlashDuration = 0.1333f;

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
        flashTimer = 0f;
        readyShown = false;
        hitboxActivated = false;
        hitboxDeactivated = false;
        boss.FaceTarget();
        boss.SetAnimBoolSafe("nailArtCharge", true);
        if (boss.NailArtChargeObj != null) boss.NailArtChargeObj.SetActive(true);
        if (boss.BladeArtReadyObj != null) boss.BladeArtReadyObj.SetActive(false);
        if (boss.BladeArtFlashObj != null) boss.BladeArtFlashObj.SetActive(false);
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
        if (boss.BladeArtReadyObj != null) boss.BladeArtReadyObj.SetActive(false);
        if (boss.BladeArtFlashObj != null) boss.BladeArtFlashObj.SetActive(false);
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
            float vx = rb.linearVelocity.x * 0.75f;
            if (boss.UseArenaBounds && boss.ArenaBounds.IsResolved)
            {
                if (boss.transform.position.x <= boss.ArenaBounds.MinX + 0.5f && vx < 0f) vx = 0f;
                if (boss.transform.position.x >= boss.ArenaBounds.MaxX - 0.5f && vx > 0f) vx = 0f;
            }
            rb.linearVelocity = new Vector2(vx, 0f);
        }
        else if (phase == Phase.Charge || phase == Phase.Start || (phase == Phase.Active && art == LumenDoubleBladeArt.GreatSlash))
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }
    }

    public override void Update()
    {
        float dt = Time.deltaTime;
        elapsed += dt;
        base.Update();

        if (flashTimer > 0f)
        {
            flashTimer -= dt;
            if (flashTimer <= 0f && boss.BladeArtFlashObj != null)
            {
                boss.BladeArtFlashObj.SetActive(false);
            }
        }

        if (phase == Phase.Charge)
        {
            if (!readyShown && elapsed >= ReadySwitchTime)
            {
                readyShown = true;
                if (boss.NailArtChargeObj != null) boss.NailArtChargeObj.SetActive(false);
                if (boss.BladeArtReadyObj != null) boss.BladeArtReadyObj.SetActive(true);
            }

            if (elapsed >= ChargeTime)
            {
                elapsed = 0f;
                boss.SetAnimBoolSafe("nailArtCharge", false);
                if (boss.NailArtChargeObj != null) boss.NailArtChargeObj.SetActive(false);
                if (boss.BladeArtReadyObj != null) boss.BladeArtReadyObj.SetActive(false);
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
        }
        else if (phase == Phase.Start && elapsed >= CycloneStartTime)
        {
            boss.SetAnimBoolSafe("cycloneStart", false);
            BeginActiveArt();
        }
        else if (phase == Phase.Active)
        {
            if (art == LumenDoubleBladeArt.GreatSlash)
            {
                if (!hitboxActivated && elapsed >= SunderHitboxDelay)
                {
                    hitboxActivated = true;
                    float dmg = boss.Profile != null ? boss.Profile.bladeArtDamage : 1f;
                    activeHitbox?.Activate(dmg);
                }
                if (hitboxActivated && !hitboxDeactivated && elapsed >= SunderHitboxEnd)
                {
                    hitboxDeactivated = true;
                    activeHitbox?.Deactivate();
                }
                if (elapsed >= SunderTotalDuration)
                {
                    phase = Phase.Recover;
                    elapsed = 0f;
                    activeHitbox?.Deactivate();
                }
            }
            else if (art == LumenDoubleBladeArt.DashSlash)
            {
                if (hitboxActivated && !hitboxDeactivated && elapsed >= GaleRendHitboxEnd)
                {
                    hitboxDeactivated = true;
                    activeHitbox?.Deactivate();
                }
                if (elapsed >= GaleRendTotalDuration)
                {
                    phase = Phase.Recover;
                    elapsed = 0f;
                    activeHitbox?.Deactivate();
                    if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                }
            }
            else // CycloneSlash
            {
                if (elapsed >= CycloneActiveTime)
                {
                    elapsed = 0f;
                    activeHitbox?.Deactivate();
                    if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                    phase = Phase.End;
                    boss.SetAnimBoolSafe("cycloneSlash", false);
                    boss.SetAnimBoolSafe("cycloneEnd", true);
                    if (boss.TempestWhirlVfxObj != null)
                    {
                        Animator twAnim = boss.TempestWhirlVfxObj.GetComponent<Animator>();
                        if (twAnim != null) twAnim.SetBool(EndingHash, true);
                    }
                }
            }
        }
        else if (phase == Phase.End && elapsed >= CycloneEndTime)
        {
            phase = Phase.Recover;
            elapsed = 0f;
            boss.SetAnimBoolSafe("cycloneEnd", false);
            if (boss.TempestWhirlVfxObj != null) boss.TempestWhirlVfxObj.SetActive(false);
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
        hitboxActivated = false;
        hitboxDeactivated = false;

        if (boss.BladeArtFlashObj != null)
        {
            flashTimer = SharpFlashDuration;
            boss.BladeArtFlashObj.SetActive(true);
            Animator fAnim = boss.BladeArtFlashObj.GetComponent<Animator>();
            if (fAnim != null)
            {
                fAnim.Rebind();
                fAnim.Play(0, 0, 0f);
            }
        }

        float dmg = boss.Profile != null ? boss.Profile.bladeArtDamage : 1f;
        switch (art)
        {
            case LumenDoubleBladeArt.CycloneSlash:
                boss.SetAnimBoolSafe("cycloneSlash", true);
                activeHitbox = boss.CycloneSlashHitbox;
                hitboxActivated = true;
                activeHitbox?.Activate(dmg);
                if (boss.TempestWhirlVfxObj != null)
                {
                    boss.TempestWhirlVfxObj.SetActive(true);
                    Animator twAnim = boss.TempestWhirlVfxObj.GetComponent<Animator>();
                    if (twAnim != null)
                    {
                        twAnim.SetBool(EndingHash, false);
                        twAnim.Play(0, 0, 0f);
                    }
                }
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
                hitboxActivated = true;
                activeHitbox?.Activate(dmg);
                if (rb != null) rb.linearVelocity = new Vector2(boss.facingDir * 20f, 0f);
                if (boss.GaleRendVfxObj != null) boss.GaleRendVfxObj.SetActive(true);
                break;
        }

        if (boss.Profile != null) boss.PlayCue(boss.Profile.bladeArtReleaseCue);
    }
}
