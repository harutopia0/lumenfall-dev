using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Drives Desolate Dive high-speed downward descent with combat i-frames and contact damage until ground impact.
/// </summary>
public class Player_DiveFallState : PlayerState
{
    /// <summary>
    /// Gets whether dashing is permitted during Dive plummet; always <c>false</c>.
    /// </summary>
    public override bool CanDashDuringState => false;

    private readonly HashSet<Collider2D> hitTargets = new HashSet<Collider2D>();

    /// <summary>
    /// Initializes a new Desolate Dive plummet state instance.
    /// </summary>
    /// <param name="player">Owning <see cref="Player"/> instance.</param>
    /// <param name="stateMachine">Parent state machine managing player states.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled by this state.</param>
    public Player_DiveFallState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Clears hit tracking, locks downward plunge speed, and grants spell i-frames.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        hitTargets.Clear();
        rb.gravityScale = 0f;
        rb.linearVelocity = new Vector2(0f, player.spells.DiveFallSpeed);

        player.health.SetInvincible(true);
    }

    /// <summary>
    /// Maintains downward dive speed and inflicts one-time contact damage against overlapped enemies.
    /// </summary>
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        Player_Spells spells = player.spells;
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

    /// <summary>
    /// Transitions immediately to <see cref="Player.diveLandState"/> once ground is detected.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (player.groundDetected)
        {
            stateMachine.ChangeState(player.diveLandState);
        }
    }

    /// <summary>
    /// Clears target tracking, restores gravity scale, and removes Dive fall spell i-frames.
    /// </summary>
    public override void Exit()
    {
        base.Exit();

        hitTargets.Clear();
        rb.gravityScale = player.defaultGravityScale;
        player.health.SetInvincible(false);
    }
}
