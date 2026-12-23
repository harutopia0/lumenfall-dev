using System.Collections.Generic;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Drives Starfall Slam / Abyssal Cataclysm high-speed downward plunge with spell i-frames and contact damage until ground impact.
/// </summary>
public class Player_StarfallPlungeState : PlayerState
{
    public static bool IsAnyPlayerPlunging { get; private set; }
    public static Player_Abilities.SpellTier ActivePlungeTier { get; private set; } = Player_Abilities.SpellTier.Base;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticPlungeState()
    {
        IsAnyPlayerPlunging = false;
        ActivePlungeTier = Player_Abilities.SpellTier.Base;
    }

    public override bool CanGaleStepDuringState => false;

    private readonly HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();
    private readonly Collider2D[] fallOverlapBuffer = new Collider2D[16];
    private Player_Abilities.SpellTier activeTier = Player_Abilities.SpellTier.Base;

    public Player_StarfallPlungeState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public bool ResumeFromSceneTransition { get; set; }

    public override void Enter()
    {
        activeTier = player.spells != null ? player.spells.ActiveSpellTier : Player_Abilities.SpellTier.Base;
        anim.SetInteger("spellTier", (int)activeTier);

        base.Enter();

        bool resumingTransition = ResumeFromSceneTransition;
        if (!resumingTransition)
        {
            hitTargets.Clear();
        }
        ResumeFromSceneTransition = false;

        rb.gravityScale = 0f;
        rb.linearVelocity = new Vector2(0f, player.spells.StarfallPlungeSpeed);

        player.health.SetInvincible(true);
        player.playerVfx.SetStarfallTrailVfx(true, activeTier);
        IsAnyPlayerPlunging = true;
        ActivePlungeTier = activeTier;
        EventBus.Publish(new StarfallPlungeStateChangedEvent(true, activeTier));
        if (!resumingTransition)
        {
            player.playerAudio?.PlayStarfallPlunge();
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        Player_Spells spells = player.spells;
        rb.linearVelocity = new Vector2(0f, spells.StarfallPlungeSpeed);

        if (spells.WhatIsEnemy == 0) return;

        Vector2 origin = rb != null ? rb.position : (Vector2)player.transform.position;
        Vector2 boxCenter = origin + spells.StarfallPlungeHitboxOffset;
        ContactFilter2D filter = new ContactFilter2D
        {
            useTriggers = Physics2D.queriesHitTriggers,
            useLayerMask = true
        };
        filter.SetLayerMask(spells.WhatIsEnemy);

        int count = Physics2D.OverlapBox(boxCenter, spells.StarfallPlungeHitboxSize, 0f, filter, fallOverlapBuffer);
        for (int i = 0; i < count; i++)
        {
            Collider2D target = fallOverlapBuffer[i];
            if (target == null) continue;

            IDamageable damageable = target.GetComponent<IDamageable>();
            if (damageable == null || (damageable is Entity_Health health && health.IsDead)) continue;
            if (!hitTargets.Add(damageable)) continue;

            if (damageable is Enemy_Health enemyHealth)
            {
                enemyHealth.TakeDamage(spells.StarfallPlungeDamage, player.transform, ignoreEvasion: true);
            }
            else
            {
                damageable.TakeDamage(spells.StarfallPlungeDamage, player.transform);
            }
        }
    }

    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        if (player.groundDetected)
        {
            stateMachine.ChangeState(player.starfallLandState);
        }
    }

    public override void Exit()
    {
        base.Exit();

        hitTargets.Clear();
        player.playerVfx.SetStarfallTrailVfx(false);
        rb.gravityScale = player.defaultGravityScale;
        player.health.SetInvincible(false);
        IsAnyPlayerPlunging = false;
        EventBus.Publish(new StarfallPlungeStateChangedEvent(false, activeTier));
    }
}
