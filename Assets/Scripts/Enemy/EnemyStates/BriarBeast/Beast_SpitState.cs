using UnityEngine;

/// <summary>
/// Glob-spitting spread attack state for <see cref="Boss_BriarBeast"/>
/// (export_alt <c>Spit Retreat? -> Spit Antic -> Spit -> Spit Recover</c>, with <c>HitSpitAntic</c>/<c>HitSpit</c> hitboxes).
/// </summary>
public class Beast_SpitState : EnemyState
{
    private readonly Boss_BriarBeast beast;
    private int phase; // 0 = retreat (optional), 1 = antic, 2 = spit, 3 = recover
    private float timer;
    private int retreatDir;

    public Beast_SpitState(Boss_BriarBeast beast, StateMachine stateMachine, string animBoolName)
        : base(beast, stateMachine, animBoolName)
    {
        this.beast = beast;
    }

    public override void Enter()
    {
        base.Enter();
        if (beast.Target != null) beast.ForceFaceTarget(beast.Target.position);

        bool shouldRetreat = beast.Target != null
            && Mathf.Abs(beast.Target.position.x - beast.transform.position.x) < 6.0f
            && !beast.HitArenaWallOrEdge(-beast.facingDir);

        if (shouldRetreat)
        {
            phase = 0;
            retreatDir = -beast.facingDir;
            timer = 0.50f;
            beast.SetExclusiveAnimBool("reverse");
        }
        else
        {
            BeginSpitAntic();
        }
    }

    private void BeginSpitAntic()
    {
        phase = 1;
        timer = 0.75f;
        if (beast.Target != null) beast.ForceFaceTarget(beast.Target.position);
        beast.ActivateSpitAnticHitbox();
        beast.SetExclusiveAnimBool("spitAntic");
    }

    public override void Exit()
    {
        base.Exit();
        beast.DeactivateSpitAnticHitbox();
        beast.DeactivateSpitHitbox();
        beast.ClearAllAnimBools();
    }

    public override void Update()
    {
        base.Update();
        timer -= Time.deltaTime;

        if (phase == 0 && (timer <= 0f || beast.HitArenaWallOrEdge(retreatDir)))
        {
            BeginSpitAntic();
        }
        else if (phase == 1 && timer <= 0f)
        {
            phase = 2;
            timer = 0.25f;
            beast.DeactivateSpitAnticHitbox();
            beast.ActivateSpitHitbox();
            beast.SetExclusiveAnimBool("spit");
            beast.FireSpitGlobs();
        }
        else if (phase == 2 && timer <= 0f)
        {
            phase = 3;
            timer = beast.SpitRecoverDuration;
            beast.DeactivateSpitHitbox();
            beast.SetExclusiveAnimBool("spitRecover");
        }
        else if (phase == 3 && timer <= 0f)
        {
            stateMachine.ChangeState(beast.ScuttleState);
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        float vy = rb != null ? rb.linearVelocity.y : 0f;
        float vx = phase == 0 ? retreatDir * (beast.ScuttleSpeed * 1.5f) : 0f;
        beast.SetMovementVelocity(vx, vy, allowFlip: false);
    }
}
