using System.Collections.Generic;
using UnityEngine;

public class Player_DiveFallState : PlayerState
{
    public override bool CanDashDuringState => false;

    private const float DIVE_FALL_SPEED = -38f;
    private const float DIVE_DAMAGE = 15f;
    private readonly HashSet<Collider2D> hitTargets = new HashSet<Collider2D>();

    public Player_DiveFallState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        hitTargets.Clear();
        rb.gravityScale = 0f;
        rb.linearVelocity = new Vector2(0f, DIVE_FALL_SPEED);

        player.health.SetInvincible(true);
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        rb.linearVelocity = new Vector2(0f, DIVE_FALL_SPEED);

        Vector2 boxCenter = (Vector2)player.transform.position + new Vector2(0f, -0.4f);
        Vector2 boxSize = new Vector2(1.2f, 1.2f);
        Collider2D[] targets = Physics2D.OverlapBoxAll(boxCenter, boxSize, 0f, player.WhatIsEnemy);

        foreach (var target in targets)
        {
            if (hitTargets.Add(target))
            {
                IDamageable damageable = target.GetComponent<IDamageable>();
                damageable?.TakeDamage(DIVE_DAMAGE, player.transform);
            }
        }
    }

    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (player.groundDetected)
        {
            stateMachine.ChangeState(player.diveLandState);
        }
    }

    public override void Exit()
    {
        base.Exit();
        hitTargets.Clear();
    }
}
