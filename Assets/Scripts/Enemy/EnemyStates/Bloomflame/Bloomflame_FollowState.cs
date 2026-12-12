using UnityEngine;

/// <summary>
/// Hover/follow state for <see cref="Enemy_BloomflameBase"/> (Grimmkin Novice / Master / Nightmare).
/// Maintains hover offset around the player and picks the next attack when the attack timer expires.
/// </summary>
public class Bloomflame_FollowState : EnemyState
{
    private readonly Enemy_BloomflameBase flame;
    private float attackTimer;
    private Vector2 currentVel;
    private int lastFacingDir;
    private float turnAnimTimer;

    public Bloomflame_FollowState(Enemy_BloomflameBase flame, StateMachine stateMachine, string animBoolName)
        : base(flame, stateMachine, animBoolName)
    {
        this.flame = flame;
    }

    public override void Enter()
    {
        base.Enter();
        attackTimer = Random.Range(flame.AttackIntervalMin, flame.AttackIntervalMax);
        currentVel = rb != null ? rb.linearVelocity : Vector2.zero;
        lastFacingDir = flame.facingDir;
        turnAnimTimer = 0f;
        flame.SetExclusiveAnimBool("idle");
        flame.EnemyAudio?.SetMovementLoop(flame.Target != null);
    }

    public override void Exit()
    {
        base.Exit();
        flame.SetAnimBoolSafe("idle", false);
        flame.SetAnimBoolSafe("turnToIdle", false);
    }

    public override void Update()
    {
        base.Update();

        if (flame.Target == null)
        {
            if (flame.TryDetectPlayer(out Transform detected, flame.DetectionRadius))
            {
                flame.SetTarget(detected);
                flame.EnemyAudio?.SetMovementLoop(true);
            }
            else
            {
                return;
            }
        }

        flame.ForceFaceTarget(flame.Target.position);
        if (flame.facingDir != lastFacingDir)
        {
            lastFacingDir = flame.facingDir;
            string turnParam = flame.HasAnimParam("turn") ? "turn" : (flame.HasAnimParam("turnToIdle") ? "turnToIdle" : null);
            if (turnParam != null)
            {
                turnAnimTimer = 0.25f;
                flame.SetExclusiveAnimBool(turnParam);
            }
        }
        else if (turnAnimTimer > 0f)
        {
            turnAnimTimer -= Time.deltaTime;
            if (turnAnimTimer <= 0f)
            {
                flame.SetExclusiveAnimBool("idle");
            }
        }

        attackTimer -= Time.deltaTime;
        if (attackTimer <= 0f)
        {
            flame.PickNextAttack();
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (flame.Target == null)
        {
            flame.SetMovementVelocity(0f, 0f, allowFlip: false);
            return;
        }

        float side = flame.transform.position.x >= flame.Target.position.x ? 1f : -1f;
        float desiredX = flame.Target.position.x + side * flame.HoverOffsetX;
        flame.ProbeRoomHorizontalWalls(new Vector2(flame.Target.position.x, flame.Target.position.y + 1.0f), 45f, 1.2f, out float minX, out float maxX);
        if (flame.UseArenaBounds && flame.ArenaBounds.IsResolved)
        {
            minX = Mathf.Max(minX, flame.ArenaBounds.MinX);
            maxX = Mathf.Min(maxX, flame.ArenaBounds.MaxX);
        }
        if (desiredX <= minX + 0.5f || desiredX >= maxX - 0.5f)
        {
            side = -side;
            desiredX = flame.Target.position.x + side * flame.HoverOffsetX;
        }
        Vector2 desiredPos = flame.ClampHoverPosition(new Vector2(desiredX, flame.Target.position.y + flame.HoverOffsetY));
        Vector2 toDesired = desiredPos - (Vector2)flame.transform.position;
        Vector2 desiredVel = toDesired.sqrMagnitude > 0.25f
            ? toDesired.normalized * flame.MoveSpeed
            : Vector2.zero;

        desiredVel = flame.DeflectFlyVelocityFromWalls(desiredVel, Enemy.FlyingTerrainClearance);
        currentVel = Vector2.MoveTowards(currentVel, desiredVel, flame.FollowAcceleration * Time.fixedDeltaTime);
        flame.SetMovementVelocity(currentVel.x, currentVel.y, allowFlip: false);
    }
}
