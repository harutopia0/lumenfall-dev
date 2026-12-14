using UnityEngine;

/// <summary>
/// Temporary input-locked state during a main boss encounter roar (<c>export_alt</c> <c>Hero RoarLock</c>):
/// zeroes horizontal velocity, lets airborne player settle safely onto ground, faces the boss,
/// grants temporary invulnerability, and returns to idle/fall once the roar finishes.
/// </summary>
public class Player_RoarLockState : PlayerState
{
    private float timer;
    private Vector3 bossPosition;

    public Player_RoarLockState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>Configures the roar source position (for facing) and lock duration in seconds.</summary>
    public void Configure(Vector3 bossWorldPos, float duration)
    {
        bossPosition = bossWorldPos;
        timer = Mathf.Max(0.1f, duration);
    }

    public override void Enter()
    {
        base.Enter();
        player.ClearBufferedInputs();
        player.SetVelocity(0f, rb != null ? rb.linearVelocity.y : 0f);
        player.health?.SetExternalInvincible(true);

        float dirToBoss = bossPosition.x >= player.transform.position.x ? 1f : -1f;
        player.HandleFlip(dirToBoss);
    }

    public override void Exit()
    {
        base.Exit();
        player.health?.SetExternalInvincible(false);
        player.RefreshMoveInput();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (rb == null) return;

        float vy = Mathf.Max(rb.linearVelocity.y, -player.maxFallSpeed);
        player.SetVelocity(0f, vy);
    }

    public override void Update()
    {
        base.Update();
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            stateMachine.ChangeState(player.groundDetected ? (EntityState)player.idleState : player.fallState);
        }
    }
}
