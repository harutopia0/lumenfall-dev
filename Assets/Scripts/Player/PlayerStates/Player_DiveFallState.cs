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
    private readonly Collider2D[] fallOverlapBuffer = new Collider2D[16];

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

    public bool ResumeFromSceneTransition { get; set; }

    /// <summary>
    /// Clears hit tracking, locks downward plunge speed, and grants spell i-frames.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        bool resumingTransition = ResumeFromSceneTransition;
        if (!resumingTransition)
        {
            hitTargets.Clear();
        }
        ResumeFromSceneTransition = false;

        rb.gravityScale = 0f;
        rb.linearVelocity = new Vector2(0f, player.spells.DiveFallSpeed);

        player.health.SetInvincible(true);
        player.playerVfx.SetDiveTrailVfx(true);
        if (!resumingTransition)
        {
            player.playerAudio?.PlayDiveFall();
        }
    }

    /// <summary>
    /// Maintains downward dive speed and inflicts one-time contact damage against overlapped enemies.
    /// </summary>
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        Player_Spells spells = player.spells;
        rb.linearVelocity = new Vector2(0f, spells.DiveFallSpeed);

        if (spells.WhatIsEnemy == 0) return;

        Vector2 origin = rb != null ? rb.position : (Vector2)player.transform.position;
        Vector2 boxCenter = origin + spells.DiveFallHitboxOffset;
        ContactFilter2D filter = new ContactFilter2D
        {
            useTriggers = Physics2D.queriesHitTriggers,
            useLayerMask = true
        };
        filter.SetLayerMask(spells.WhatIsEnemy);

        int count = Physics2D.OverlapBox(boxCenter, spells.DiveFallHitboxSize, 0f, filter, fallOverlapBuffer);
        for (int i = 0; i < count; i++)
        {
            Collider2D target = fallOverlapBuffer[i];
            if (target == null || !hitTargets.Add(target)) continue;

            IDamageable damageable = target.GetComponent<IDamageable>();
            if (damageable == null || (damageable is Entity_Health health && health.IsDead)) continue;

            if (damageable is Enemy_Health enemyHealth)
            {
                enemyHealth.TakeDamage(spells.DiveFallDamage, player.transform, ignoreEvasion: true);
            }
            else
            {
                damageable.TakeDamage(spells.DiveFallDamage, player.transform);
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
        player.playerVfx.SetDiveTrailVfx(false);
        rb.gravityScale = player.defaultGravityScale;
        player.health.SetInvincible(false);
    }
}
