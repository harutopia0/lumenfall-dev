using System.Collections.Generic;
using UnityEngine;

public class Player_DiveFallState : PlayerState
{
    public override bool CanDashDuringState => false;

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
        float diveSpeed = player.spells != null ? player.spells.DiveFallSpeed : -38f;
        rb.linearVelocity = new Vector2(0f, diveSpeed);

        player.health.SetInvincible(true);
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        Player_Spells spells = player.spells;
        if (spells == null) return;

        rb.linearVelocity = new Vector2(0f, spells.DiveFallSpeed);

        Vector2 boxCenter = (Vector2)player.transform.position + spells.DiveFallHitboxOffset;
        Collider2D[] targets = Physics2D.OverlapBoxAll(boxCenter, spells.DiveFallHitboxSize, 0f, spells.WhatIsEnemy);

        foreach (var target in targets)
        {
            if (hitTargets.Add(target))
            {
                IDamageable damageable = target.GetComponent<IDamageable>();
                damageable?.TakeDamage(spells.DiveFallDamage, player.transform);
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
        rb.gravityScale = player.defaultGravityScale;
        player.health.SetInvincible(false);
    }
}
