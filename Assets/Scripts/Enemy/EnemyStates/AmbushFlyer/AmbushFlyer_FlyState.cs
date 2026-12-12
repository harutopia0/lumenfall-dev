using UnityEngine;

/// <summary>
/// Active flight state for <see cref="Enemy_AmbushFlyer"/>: drifts smoothly toward the player
/// with gentle vertical bobbing, or hovers back near spawn if the player disengages.
/// </summary>
public class AmbushFlyer_FlyState : EnemyState
{
    private readonly Enemy_AmbushFlyer flyer;
    private Vector2 currentVel;
    private float buzzTimer;
    private Vector2 buzzOffset;
    private int lastFacingDir;
    private float turnAnimTimer;
    private Vector2 hoverAnchor;

    public AmbushFlyer_FlyState(Enemy_AmbushFlyer flyer, StateMachine stateMachine, string animBoolName)
        : base(flyer, stateMachine, animBoolName)
    {
        this.flyer = flyer;
    }

    public override void Enter()
    {
        base.Enter();
        bobPhase = Random.Range(0f, Mathf.PI * 2f);
        buzzTimer = 0f;
        buzzOffset = Vector2.zero;
        hoverAnchor = flyer.transform.position;
        currentVel = rb != null ? rb.linearVelocity : Vector2.zero;
        lastFacingDir = flyer.facingDir;
        turnAnimTimer = 0f;
        flyer.SetExclusiveAnimBool("fly");
        flyer.SetInvulnerable(false);
        if (flyer.ContactDamage != null) flyer.ContactDamage.enabled = true;
        flyer.EnemyAudio?.SetMovementLoop(true);
    }

    public override void Exit()
    {
        base.Exit();
        flyer.SetAnimBoolSafe("fly", false);
        flyer.SetAnimBoolSafe("turnToFly", false);
        flyer.EnemyAudio?.SetMovementLoop(false);
    }

    public override void Update()
    {
        base.Update();
        if (flyer.facingDir != lastFacingDir)
        {
            lastFacingDir = flyer.facingDir;
            if (flyer.HasAnimParam("turnToFly"))
            {
                turnAnimTimer = 0.17f;
                flyer.SetExclusiveAnimBool("turnToFly");
            }
        }
        else if (turnAnimTimer > 0f)
        {
            turnAnimTimer -= Time.deltaTime;
            if (turnAnimTimer <= 0f)
            {
                flyer.SetExclusiveAnimBool("fly");
            }
        }

        if (flyer.Target == null)
        {
            buzzTimer -= Time.deltaTime;
            if (buzzTimer <= 0f)
            {
                buzzTimer = Random.Range(0.75f, 1.0f);
                buzzOffset = Random.insideUnitCircle * 1.0f;
            }

            if (flyer.TryDetectPlayer(out Transform detected, flyer.AlertRadius))
            {
                flyer.SetTarget(detected);
            }
        }

        if (flyer.Target != null)
        {
            float dist = Vector2.Distance(flyer.transform.position, flyer.Target.position);
            if (dist > flyer.LoseAggroRadius)
            {
                flyer.SetTarget(null);
                hoverAnchor = flyer.transform.position;
            }
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        bobPhase += Time.fixedDeltaTime * flyer.BobFrequency;
        float bobY = Mathf.Sin(bobPhase) * flyer.BobAmplitude;

        Vector2 desiredVel;
        if (flyer.Target != null)
        {
            Vector2 dir = ((Vector2)flyer.Target.position - (Vector2)flyer.transform.position).normalized;
            desiredVel = dir * flyer.MoveSpeed + Vector2.up * bobY;
        }
        else
        {
            Vector2 goal = hoverAnchor + buzzOffset;
            Vector2 toGoal = goal - (Vector2)flyer.transform.position;
            desiredVel = toGoal.sqrMagnitude > 0.04f
                ? toGoal.normalized * 1.75f + Vector2.up * bobY
                : Vector2.up * bobY;
        }

        currentVel = Vector2.MoveTowards(currentVel, desiredVel, flyer.FlyAcceleration * Time.fixedDeltaTime);
        currentVel = flyer.DeflectFlyVelocityFromWalls(currentVel, Enemy.FlyingTerrainClearance);
        flyer.SetMovementVelocity(currentVel.x, currentVel.y, allowFlip: true);
    }

    private float bobPhase;
}
