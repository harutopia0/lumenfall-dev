using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Roll-charge and wall-bounce ballistic slam state for <see cref="Boss_BriarBeast"/>
/// (export_alt <c>RC Antic 0.85s (Invincible + RollUp + 15 recoil) -> RC Charge 25 -> RC Launch (jumpX*1.25, vy=48) -> RC Land</c>).
/// </summary>
public class Beast_RollChargeState : EnemyState
{
    private readonly Boss_BriarBeast beast;
    private int phase; // 0 = antic recoil, 1 = roll charge, 2 = wall bounce air, 3 = land
    private float timer;
    private float airTime;
    private float recoilVx;
    private int chargeDir;

    public Beast_RollChargeState(Boss_BriarBeast beast, StateMachine stateMachine, string animBoolName)
        : base(beast, stateMachine, animBoolName)
    {
        this.beast = beast;
    }

    public override void Enter()
    {
        base.Enter();
        phase = 0;
        timer = 0.85f;
        airTime = 0f;
        if (beast.Target != null) beast.ForceFaceTarget(beast.Target.position);
        chargeDir = beast.facingDir;
        recoilVx = -chargeDir * beast.RollAnticRecoilSpeed;

        beast.SetInvulnerable(true);
        beast.ActivateHitBallHitbox();
        beast.SetRollEffectActive(true);
        beast.SetExclusiveAnimBool("rollUp");
    }

    public override void Exit()
    {
        base.Exit();
        beast.SetInvulnerable(false);
        beast.SetRollEffectActive(false);
        beast.DeactivateHitBallHitbox();
        beast.EnemyAudio?.SetMovementLoop(false);
        beast.ClearAllAnimBools();
    }

    public override void Update()
    {
        base.Update();
        timer -= Time.deltaTime;

        if (phase == 0 && timer <= 0f)
        {
            phase = 1;
            timer = beast.MaxRollDuration;
            beast.SetExclusiveAnimBool("roll");
            beast.EnemyAudio?.SetMovementLoop(true);
        }
        else if (phase == 1 && (beast.HitArenaWallOrEdge(chargeDir) || timer <= 0f))
        {
            phase = 2;
            timer = 2.5f;
            airTime = 0f;
            beast.SetRollEffectActive(false);
            beast.SetExclusiveAnimBool("roll");
            beast.EnemyAudio?.SetMovementLoop(false);
            beast.PlayWallHitSfx();
            EventBus.Publish(new CameraShakeEvent(0.35f));
            LaunchBounceToPlayer();
        }
        else if (phase == 2)
        {
            airTime += Time.deltaTime;
            bool landed = airTime >= 0.20f && rb != null && rb.linearVelocity.y <= 0.5f && beast.HasGroundFloorContact();
            if (landed || timer <= 0f)
            {
                phase = 3;
                timer = beast.RollEndDuration;
                beast.DeactivateHitBallHitbox();
                beast.SetInvulnerable(false);
                beast.SetExclusiveAnimBool("rollEnd");
                EventBus.Publish(new CameraShakeEvent(0.45f));
            }
        }
        else if (phase == 3 && timer <= 0f)
        {
            stateMachine.ChangeState(beast.ScuttleState);
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (phase == 0)
        {
            float vy = rb != null ? rb.linearVelocity.y : 0f;
            if (beast.HitArenaWallOrEdge(-chargeDir)) recoilVx = 0f;
            else recoilVx *= Mathf.Pow(0.8f, Time.fixedDeltaTime * 50f);
            beast.SetMovementVelocity(recoilVx, vy, allowFlip: false);
        }
        else if (phase == 1)
        {
            float vy = rb != null ? rb.linearVelocity.y : 0f;
            beast.SetMovementVelocity(chargeDir * beast.RollChargeSpeed, vy, allowFlip: false);
        }
        else if (phase == 3)
        {
            float vy = rb != null ? rb.linearVelocity.y : 0f;
            beast.SetMovementVelocity(0f, vy, allowFlip: false);
        }
    }

    private void LaunchBounceToPlayer()
    {
        if (rb == null) return;
        float selfX = beast.transform.position.x;
        float targetX = beast.Target != null ? beast.ClampBounceTargetX(beast.Target.position.x) : selfX - chargeDir * 6f;
        float jumpVx = Mathf.Clamp((targetX - selfX) * 1.25f, -24f, 24f);
        rb.linearVelocity = new Vector2(jumpVx, 48f);
        beast.HandleFlip(jumpVx);
    }
}
