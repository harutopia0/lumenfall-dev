using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Holds <see cref="Boss_LumenDouble"/> stationary in a dramatic stance during intro roar lock
/// or Phase 2 transition so the boss never moves or attacks while the player is locked.
/// </summary>
public class LumenDouble_IntroRoarState : EnemyState
{
    private readonly Boss_LumenDouble boss;
    private float remainingDuration;
    private bool isPhaseShift;

    public LumenDouble_IntroRoarState(Boss_LumenDouble boss, StateMachine stateMachine, string animBoolName)
        : base(boss, stateMachine, animBoolName)
    {
        this.boss = boss;
    }

    public void Prepare(float duration, bool phaseShift = false)
    {
        remainingDuration = Mathf.Max(0.05f, duration);
        isPhaseShift = phaseShift;
    }

    public override void Enter()
    {
        boss.DeactivateAllHitboxes();
        boss.DeactivateAllChildVfx();
        boss.FaceTarget(0.08f);
        boss.SetExclusiveAnimBool(isPhaseShift ? "wailAntic" : "nailArtCharge");

        if (rb != null)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }

        if (isPhaseShift)
        {
            boss.SetShadowDashInvulnerable(true);
            if (boss.BladeArtFlashObj != null)
            {
                boss.BladeArtFlashObj.SetActive(true);
                Animator fAnim = boss.BladeArtFlashObj.GetComponent<Animator>();
                if (fAnim != null)
                {
                    fAnim.Rebind();
                    fAnim.Play(0, 0, 0f);
                }
            }
            if (boss.Profile != null)
            {
                boss.PlayCue(boss.Profile.wailCue.IsValid ? boss.Profile.wailCue : boss.Profile.bladeArtChargeCue);
            }
            EventBus.Publish(new CameraShakeEvent(0.35f));
        }
    }

    public override void Exit()
    {
        if (isPhaseShift)
        {
            boss.SetShadowDashInvulnerable(false);
        }
        if (boss.BladeArtFlashObj != null)
        {
            boss.BladeArtFlashObj.SetActive(false);
        }
        isPhaseShift = false;
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (rb != null)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }
    }

    public override void Update()
    {
        base.Update();
        remainingDuration -= Time.deltaTime;
        if (remainingDuration <= 0f)
        {
            stateMachine.ChangeState(boss.NeutralState);
        }
    }
}
