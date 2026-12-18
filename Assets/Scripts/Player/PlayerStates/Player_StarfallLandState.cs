using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Handles Starfall Slam (Lv1) and Abyssal Cataclysm (Lv2) ground impact shockwaves, camera shake,
/// breakable-floor destruction, and post-exit 0.4s combat i-frames matching <c>export_alt</c>.
/// </summary>
public class Player_StarfallLandState : PlayerState
{
    private Player_Abilities.SpellTier activeTier = Player_Abilities.SpellTier.Base;
    private float? cachedGroundSurfaceY;
    private float landElapsed;
    private bool megaWaveTriggered;

    public override bool CanGaleStepDuringState => false;

    public Player_StarfallLandState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        activeTier = player.spells != null ? player.spells.ActiveSpellTier : Player_Abilities.SpellTier.Base;
        anim.SetInteger("spellTier", (int)activeTier);

        base.Enter();

        landElapsed = 0f;
        megaWaveTriggered = false;
        player.health.SetInvincible(true);
        rb.gravityScale = player.defaultGravityScale;
        rb.linearVelocity = Vector2.zero;

        cachedGroundSurfaceY = null;
        if (player.TryGetGroundSurfaceY(out float surfaceY))
        {
            cachedGroundSurfaceY = surfaceY;
            float feetOffset = player.GetColliderFeetOffset();
            Vector2 snappedPos = new Vector2(rb.position.x, surfaceY + feetOffset);
            rb.position = snappedPos;
            player.transform.position = new Vector3(snappedPos.x, snappedPos.y, player.transform.position.z);
            Physics2D.SyncTransforms();
        }

        bool isUpgraded = activeTier == Player_Abilities.SpellTier.Upgraded;
        Player_Spells.StarfallSlamSettings cfg = player.spells.StarfallSlam;
        EventBus.Publish(new CameraShakeEvent(isUpgraded ? cfg.lv2LandTrauma : cfg.lv1LandTrauma));
        if (isUpgraded)
        {
            player.playerAudio?.PlayCataclysmImpact();
        }
        else
        {
            player.playerAudio?.PlayStarfallImpact();
        }

        GameObject shockwave = player.spells.TriggerStarfallShockwave(activeTier, cachedGroundSurfaceY);
        if (shockwave == null)
        {
            player.spells.CheckAndBreakFloor();
        }
    }

    public override void AnimationTrigger(string triggerName)
    {
        base.AnimationTrigger(triggerName);

        if (triggerName == "CataclysmMegaWave")
        {
            TrySpawnCataclysmMegaWave();
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        rb.linearVelocity = Vector2.zero;
    }

    public override void Update()
    {
        base.Update();

        if (stateMachine.currentState != this) return;

        landElapsed += Time.deltaTime;
        Player_Spells.StarfallSlamSettings cfg = player.spells.StarfallSlam;
        if (activeTier == Player_Abilities.SpellTier.Upgraded && !megaWaveTriggered && landElapsed >= cfg.cataclysmMegaWaveDelay)
        {
            TrySpawnCataclysmMegaWave();
        }

        float maxLandDuration = activeTier == Player_Abilities.SpellTier.Upgraded ? cfg.lv2LandDuration : cfg.lv1LandDuration;
        if (triggerCalled || landElapsed >= maxLandDuration)
        {
            if (player.groundDetected)
            {
                stateMachine.ChangeState(player.moveInput.x != 0
                    ? (EntityState)player.runState
                    : player.idleState);
            }
            else
            {
                stateMachine.ChangeState(player.fallState);
            }
        }
    }

    public override void Exit()
    {
        base.Exit();

        rb.gravityScale = player.defaultGravityScale;
        player.health.SetInvincible(false);
        player.health.GrantPostSpellInvulnerability(player.spells.StarfallPostLandInvulnDuration);
    }

    private void TrySpawnCataclysmMegaWave()
    {
        if (megaWaveTriggered || activeTier != Player_Abilities.SpellTier.Upgraded) return;
        megaWaveTriggered = true;
        player.spells.TriggerCataclysmMegaWave(cachedGroundSurfaceY);
    }
}
