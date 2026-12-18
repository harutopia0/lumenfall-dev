using UnityEngine;
using Lumenfall.Core;

public class Player_DeadState : PlayerState
{
    private const float DeathRespawnDelay = 1.2f;
    private float deathTimer;
    private bool respawnRequested;

    public override bool CanGaleStepDuringState => false;

    public Player_DeadState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        deathTimer = DeathRespawnDelay;
        respawnRequested = false;

        // Disable player input and movement
        input.Disable();

        // Disable player physics
        rb.simulated = false; // Disable physics simulation for the player
    }

    public override void Update()
    {
        base.Update();

        if (respawnRequested) return;

        deathTimer -= Time.deltaTime;
        if (deathTimer <= 0f)
        {
            respawnRequested = true;
            EventBus.Publish(new PlayerDeathRespawnRequestedEvent());
        }
    }
}
