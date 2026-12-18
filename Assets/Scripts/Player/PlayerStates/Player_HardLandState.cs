using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Locks horizontal control briefly after a long fall while playing the hard-landing animation, VFX, and camera shake.
/// </summary>
public class Player_HardLandState : PlayerState
{
    /// <summary>
    /// Gets whether dashing is permitted during hard-land recovery; always <c>false</c>.
    /// </summary>
    public override bool CanGaleStepDuringState => false;

    /// <summary>
    /// Initializes a new hard-landing state instance.
    /// </summary>
    public Player_HardLandState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Halts horizontal velocity, resets fall timer, spawns hard-land radial lines VFX, and shakes the camera.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        player.ResetFallTimer();
        player.SetVelocity(0f, 0f);
        stateTimer = player.hardLandingTime;

        player.playerVfx.PlayHardLandVfx(player.GetFeetPosition());
        player.playerAudio?.PlayHardLand();
        EventBus.Publish(new CameraShakeEvent(0.45f));
    }

    /// <summary>
    /// Keeps horizontal velocity zeroed while allowing gravity to settle the player on the ground.
    /// </summary>
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        player.SetVelocity(0f, rb.linearVelocity.y);
    }

    /// <summary>
    /// Exits to run or idle once the hard-land animation trigger or recovery timer finishes.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (triggerCalled || stateTimer <= 0f)
        {
            if (player.moveInput.x != 0)
            {
                stateMachine.ChangeState(player.runState);
            }
            else
            {
                stateMachine.ChangeState(player.idleState);
            }
        }
    }
}

