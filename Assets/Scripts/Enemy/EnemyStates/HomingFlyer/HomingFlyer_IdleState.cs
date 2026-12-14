using UnityEngine;

/// <summary>
/// Gentle <c>IdleBuzz</c> hover state for <see cref="Enemy_HomingFlyer"/> (Folly / Mage Balloon).
/// Roams within 2.0u around spawn and enters <see cref="Enemy_HomingFlyer.ChaseState"/> immediately upon spotting the player.
/// </summary>
public class HomingFlyer_IdleState : EnemyState
{
    private readonly Enemy_HomingFlyer flyer;
    private int lastFacingDir;
    private float turnAnimTimer;
    private float buzzTimer;
    private Vector2 buzzOffset;
    private Vector2 currentVel;

    public HomingFlyer_IdleState(Enemy_HomingFlyer flyer, StateMachine stateMachine, string animBoolName)
        : base(flyer, stateMachine, animBoolName)
    {
        this.flyer = flyer;
    }

    public override void Enter()
    {
        base.Enter();
        lastFacingDir = flyer.facingDir;
        turnAnimTimer = 0f;
        buzzTimer = 0f;
        buzzOffset = Vector2.zero;
        currentVel = rb != null ? rb.linearVelocity : Vector2.zero;
        flyer.SetExclusiveAnimBool("idle");
    }

    public override void Exit()
    {
        base.Exit();
        flyer.SetAnimBoolSafe("idle", false);
        flyer.SetAnimBoolSafe("turnToIdle", false);
    }

    public override void Update()
    {
        base.Update();
        if (flyer.facingDir != lastFacingDir)
        {
            lastFacingDir = flyer.facingDir;
            if (flyer.HasAnimParam("turnToIdle"))
            {
                turnAnimTimer = 0.17f;
                flyer.SetExclusiveAnimBool("turnToIdle");
            }
        }
        else if (turnAnimTimer > 0f)
        {
            turnAnimTimer -= Time.deltaTime;
            if (turnAnimTimer <= 0f)
            {
                flyer.SetExclusiveAnimBool("idle");
            }
        }

        buzzTimer -= Time.deltaTime;
        if (buzzTimer <= 0f)
        {
            buzzTimer = Random.Range(0.75f, 1.0f);
            buzzOffset = Random.insideUnitCircle * 2.0f;
        }

        if (flyer.TryDetectPlayer(out Transform detected))
        {
            flyer.SetTarget(detected);
            stateMachine.ChangeState(flyer.ChaseState);
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        Vector2 goal = (Vector2)flyer.SpawnPosition + buzzOffset;
        Vector2 toGoal = goal - (Vector2)flyer.transform.position;
        Vector2 desired = toGoal.sqrMagnitude > 0.04f ? toGoal.normalized * 2.0f : Vector2.zero;
        desired = flyer.DeflectFlyVelocityFromWalls(desired, Enemy.FlyingTerrainClearance);
        currentVel = Vector2.MoveTowards(currentVel, desired, 6.5f * Time.fixedDeltaTime);
        flyer.SetMovementVelocity(currentVel.x, currentVel.y, allowFlip: true);
    }
}
