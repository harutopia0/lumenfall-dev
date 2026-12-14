using UnityEngine;

/// <summary>
/// Scuttle patrol/positioning state for <see cref="Boss_BriarBeast"/>
/// (export_alt <c>Lobster :: Control</c>: Idle 0.5..1.0s -> Move Choice -> Forward/Back Scuttle 0.5..1.0s -> Scuttle End -> Attack Choice).
/// </summary>
public class Beast_ScuttleState : EnemyState
{
    private enum SubPhase
    {
        Idle,
        Scuttle,
        ScuttleEnd
    }

    private readonly Boss_BriarBeast beast;
    private SubPhase subPhase;
    private float timer;
    private int moveDir;
    private bool isReversing;

    public Beast_ScuttleState(Boss_BriarBeast beast, StateMachine stateMachine, string animBoolName)
        : base(beast, stateMachine, animBoolName)
    {
        this.beast = beast;
    }

    public override void Enter()
    {
        base.Enter();
        EnterIdlePhase();
    }

    public override void Exit()
    {
        base.Exit();
        beast.SetAnimBoolSafe("idle", false);
        beast.SetAnimBoolSafe("walk", false);
        beast.SetAnimBoolSafe("reverse", false);
        beast.SetAnimBoolSafe("turn", false);
    }

    private void EnterIdlePhase()
    {
        subPhase = SubPhase.Idle;
        timer = Random.Range(0.5f, 1.0f);
        moveDir = 0;
        isReversing = false;
        beast.SetExclusiveAnimBool("idle");
    }

    public override void Update()
    {
        base.Update();

        if (beast.Target == null)
        {
            if (beast.TryDetectPlayer(out Transform detected, beast.DetectionRadius))
            {
                beast.SetTarget(detected);
            }
            else
            {
                moveDir = 0;
                beast.SetExclusiveAnimBool("idle");
                return;
            }
        }

        timer -= Time.deltaTime;

        if (subPhase == SubPhase.Idle)
        {
            beast.ForceFaceTarget(beast.Target.position);
            if (timer <= 0f)
            {
                float r = Random.value;
                if (r < 0.35f)
                {
                    StartScuttle(reverse: false);
                }
                else if (r < 0.65f && !beast.HitArenaWallOrEdge(-beast.facingDir))
                {
                    StartScuttle(reverse: true);
                }
                else
                {
                    beast.PickNextAttack();
                }
            }
        }
        else if (subPhase == SubPhase.Scuttle)
        {
            if (timer <= 0f || beast.HitArenaWallOrEdge(moveDir))
            {
                subPhase = SubPhase.ScuttleEnd;
                timer = Random.Range(0.05f, 0.45f);
                moveDir = 0;
                beast.SetExclusiveAnimBool("idle");
            }
        }
        else if (subPhase == SubPhase.ScuttleEnd && timer <= 0f)
        {
            beast.PickNextAttack();
        }
    }

    private void StartScuttle(bool reverse)
    {
        subPhase = SubPhase.Scuttle;
        timer = Random.Range(0.5f, 1.0f);
        isReversing = reverse;
        moveDir = reverse ? -beast.facingDir : beast.facingDir;
        beast.SetExclusiveAnimBool(reverse ? "reverse" : "walk");
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        float vy = rb != null ? rb.linearVelocity.y : 0f;
        beast.SetMovementVelocity(moveDir * beast.ScuttleSpeed, vy, allowFlip: false);
    }
}
