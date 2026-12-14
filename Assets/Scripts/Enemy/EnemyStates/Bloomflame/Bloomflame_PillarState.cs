using UnityEngine;

/// <summary>
/// Floor flame-pillar summoning state unlocked by <see cref="Enemy_BloomflameDread"/> (Grimmkin Nightmare).
/// Matches export_alt <c>Pillar Antic (0.50s) -> [Check Ground (0.25s) -> Spawn Pillar -> Wait (0.75s)] x 3 -> Tele Out</c>.
/// </summary>
public class Bloomflame_PillarState : EnemyState
{
    private const float ThrowClipDuration = 0.25f;

    private readonly Enemy_BloomflameBase flame;
    private int phase; // 0 = antic (0.50s), 1 = check ground (0.25s), 2 = post-spawn wait (0.75s)
    private int pillarsSpawned;
    private float timer;
    private bool returnedToIdle;

    public Bloomflame_PillarState(Enemy_BloomflameBase flame, StateMachine stateMachine, string animBoolName)
        : base(flame, stateMachine, animBoolName)
    {
        this.flame = flame;
    }

    public override void Enter()
    {
        base.Enter();
        phase = 0;
        pillarsSpawned = 0;
        returnedToIdle = false;
        timer = 0.50f;
        flame.SetExclusiveAnimBool("throwAntic");
        flame.PlaySpiralPrepareSfx();
    }

    public override void Exit()
    {
        base.Exit();
        flame.ClearAllAnimBools();
    }

    public override void Update()
    {
        base.Update();
        timer -= Time.deltaTime;
        if (phase == 2 && !returnedToIdle && timer <= flame.PillarInterval - ThrowClipDuration)
        {
            returnedToIdle = true;
            flame.SetExclusiveAnimBool("idle");
        }
        if (timer > 0f) return;

        if (phase == 0)
        {
            phase = 1;
            timer = 0.25f;
        }
        else if (phase == 1)
        {
            if (!flame.SpawnFlamePillarAtTarget())
            {
                stateMachine.ChangeState(flame.TeleportState);
                return;
            }

            returnedToIdle = false;
            flame.SetExclusiveAnimBool("throw");
            pillarsSpawned++;
            phase = 2;
            timer = flame.PillarInterval;
        }
        else
        {
            if (pillarsSpawned < flame.PillarCount)
            {
                phase = 1;
                timer = 0.25f;
            }
            else
            {
                stateMachine.ChangeState(flame.TeleportState);
            }
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        flame.SetMovementVelocity(0f, 0f, allowFlip: false);
    }
}
