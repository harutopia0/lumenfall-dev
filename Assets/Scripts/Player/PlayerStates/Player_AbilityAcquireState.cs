using System;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Full modded ability-acquire sequence matching export_alt's exact <c>Ruins1_24</c> (<c>Get Quake</c>)
/// and <c>Fungus1_04</c> (<c>Shiny Control</c>) flows:
/// - Spell/Wings/Crystal/Void: bursts all 136 <see cref="SpellGetOrbVFX"/> at t=0 (<c>idleTime 2.5..4.5s</c>),
///   levitates smoothly during <c>Start (3.0s)</c> + <c>Rumble (2.0s)</c>, plays climax + upright fall + kneel + popup + <c>CollectNormal3</c>.
/// - NormalItem: kneels (<c>CollectNormal1</c>), crisp white flash (<c>CollectNormal2</c>), popup, stands via <c>CollectNormal3</c>.
/// </summary>
public class Player_AbilityAcquireState : PlayerState
{
    private enum Phase
    {
        StartClip = 0,
        AbsorbOrbs = 1,
        ClimaxClip = 2,
        FallToGround = 3,
        LandClip = 4,
        WaitPopup = 5,
        StandUpClip = 6
    }

    private static readonly int AnimCollectNormal1 = Animator.StringToHash("CollectNormal1");
    private static readonly int AnimCollectNormal2 = Animator.StringToHash("CollectNormal2");
    private static readonly int AnimCollectNormal3 = Animator.StringToHash("CollectNormal3");
    private static readonly int AnimCollectMagical1 = Animator.StringToHash("CollectMagical1");
    private static readonly int AnimCollectMagical2Intro = Animator.StringToHash("CollectMagical2Intro");
    private static readonly int AnimCollectMagical2 = Animator.StringToHash("CollectMagical2");
    private static readonly int AnimCollectMagical3b = Animator.StringToHash("CollectMagical3b");
    private static readonly int AnimCollectSeraphLand = Animator.StringToHash("CollectSeraphLand");
    private static readonly int AnimCollectSurge1 = Animator.StringToHash("CollectSurge1");
    private static readonly int AnimCollectSurge2 = Animator.StringToHash("CollectSurge2");
    private static readonly int AnimCollectSurge3 = Animator.StringToHash("CollectSurge3");
    private static readonly int AnimCollectSurge4 = Animator.StringToHash("CollectSurge4");
    private static readonly int AnimCollectVoidTempest = Animator.StringToHash("CollectVoidTempest");
    private static readonly int AnimJumpFall = Animator.StringToHash("jump/fall");

    private AbilityId targetAbilityId;
    private AbilityDisplayData displayData;
    private Vector3 pickupOrigin;
    private Action onUnlockedCallback;
    private bool skipPopupForTest;
    private float speedMultiplier = 1f;

    private Phase currentPhase;
    private float phaseTimer;
    private float subLoopTimer;
    private bool subLoopSwitched;
    private float savedGravityScale;
    private Vector3 startPosition;
    private float rumbleStartY;
    private bool popupClosedReceived;
    private bool subscribedPopupClosed;
    private bool isVoidUpgrade;

    public override bool CanGaleStepDuringState => false;

    public Player_AbilityAcquireState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Configures the ability, display metadata, pickup origin, and optional test speed-up before entering state.
    /// </summary>
    public void Configure(
        AbilityId abilityId,
        AbilityDisplayData data,
        Vector3 origin,
        Action onUnlocked = null,
        bool skipPopup = false,
        float playbackSpeedMultiplier = 1f)
    {
        targetAbilityId = abilityId;
        displayData = data;
        pickupOrigin = origin;
        onUnlockedCallback = onUnlocked;
        skipPopupForTest = skipPopup;
        speedMultiplier = Mathf.Max(0.25f, playbackSpeedMultiplier);
        isVoidUpgrade = abilityId == AbilityId.UmbralVeil
            || abilityId == AbilityId.EclipseLance
            || abilityId == AbilityId.AbyssalCataclysm
            || abilityId == AbilityId.VoidTempest;
    }

    public override void Enter()
    {
        base.Enter();

        player.SetInputIgnored(true);
        player.ResyncMovementInputAndClearBuffers();
        player.ResetLook();
        player.ResetFallTimer();
        player.SetVelocity(0f, 0f);

        savedGravityScale = rb != null ? rb.gravityScale : 4.5f;
        startPosition = player.transform.position;
        rumbleStartY = startPosition.y + 1.5f;
        popupClosedReceived = false;

        EventBus.Subscribe<AbilityAcquirePopupClosedEvent>(OnPopupClosed);
        subscribedPopupClosed = true;

        PlayStartPhase();
    }

    public override void Exit()
    {
        base.Exit();

        if (rb != null)
        {
            rb.gravityScale = savedGravityScale;
            rb.linearVelocity = Vector2.zero;
        }

        if (subscribedPopupClosed)
        {
            EventBus.Unsubscribe<AbilityAcquirePopupClosedEvent>(OnPopupClosed);
            subscribedPopupClosed = false;
        }

        if (anim != null)
        {
            anim.speed = 1f;
            anim.SetBool("isMidAir", false);
        }

        player.SetInputIgnored(false);
        player.ResyncMovementInputAndClearBuffers();
    }

    public override void Update()
    {
        base.Update();

        float dt = Time.deltaTime * speedMultiplier;
        phaseTimer -= dt;
        subLoopTimer -= dt;

        switch (currentPhase)
        {
            case Phase.StartClip:
                if (IsLevitatingStyle() && rb != null)
                {
                    rb.gravityScale = 0f;
                    rb.linearVelocity = Vector2.zero;
                    float t = 1f - Mathf.Clamp01(phaseTimer / 3.0f);
                    Vector3 p = player.transform.position;
                    p.y = Mathf.Lerp(startPosition.y, rumbleStartY, t * t * (3f - 2f * t));
                    player.transform.position = p;
                }

                if (phaseTimer <= 0f)
                {
                    if (displayData.acquireStyle == AbilityAcquireStyle.NormalItem
                        || displayData.acquireStyle == AbilityAcquireStyle.CrystalSurge)
                    {
                        EnterClimaxPhase();
                    }
                    else
                    {
                        EnterAbsorbOrbsPhase();
                    }
                }
                break;

            case Phase.AbsorbOrbs:
                if (IsLevitatingStyle())
                {
                    if (!subLoopSwitched && subLoopTimer <= 0f)
                    {
                        subLoopSwitched = true;
                        PlayClip(AnimCollectMagical2);
                    }
                    if (rb != null)
                    {
                        rb.gravityScale = 0f;
                        rb.linearVelocity = Vector2.zero;
                        float t = 1f - Mathf.Clamp01(phaseTimer / 2.0f);
                        Vector3 p = player.transform.position;
                        p.y = Mathf.Lerp(rumbleStartY, rumbleStartY + 0.5f, t);
                        player.transform.position = p;
                    }
                }

                if (phaseTimer <= 0f)
                {
                    EnterClimaxPhase();
                }
                break;

            case Phase.ClimaxClip:
                if (phaseTimer <= 0f)
                {
                    if (displayData.acquireStyle == AbilityAcquireStyle.CrystalSurge)
                    {
                        EnterLandPhase();
                    }
                    else if (IsLevitatingStyle())
                    {
                        EnterFallToGroundPhase();
                    }
                    else
                    {
                        UnlockAndShowPopup();
                    }
                }
                break;

            case Phase.FallToGround:
                if (anim != null && rb != null)
                {
                    anim.SetFloat("yVelocity", rb.linearVelocity.y);
                }
                if (player.groundDetected || phaseTimer <= 0f)
                {
                    EnterLandPhase();
                }
                break;

            case Phase.LandClip:
                if (phaseTimer <= 0f)
                {
                    UnlockAndShowPopup();
                }
                break;

            case Phase.WaitPopup:
                if (popupClosedReceived)
                {
                    EnterStandUpPhase();
                }
                break;

            case Phase.StandUpClip:
                if (phaseTimer <= 0f)
                {
                    stateMachine.ChangeState(player.idleState);
                }
                break;
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        if (currentPhase != Phase.FallToGround && rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    private bool IsLevitatingStyle()
    {
        return displayData.acquireStyle == AbilityAcquireStyle.MagicalSpell
            || displayData.acquireStyle == AbilityAcquireStyle.SeraphWings
            || displayData.acquireStyle == AbilityAcquireStyle.VoidScream;
    }

    private void PlayStartPhase()
    {
        currentPhase = Phase.StartClip;

        if (anim != null) anim.speed = speedMultiplier;

        SoundCue startCue = player.AcquireNormalStartCue;
        if (isVoidUpgrade && player.AcquireShadowStartCue.IsValid)
        {
            startCue = player.AcquireShadowStartCue;
        }
        else if (IsLevitatingStyle() && player.AcquireSpellStartCue.IsValid)
        {
            startCue = player.AcquireSpellStartCue;
        }

        if (startCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.Play2D(startCue);
        }

        if (displayData.acquireStyle == AbilityAcquireStyle.NormalItem)
        {
            PlayClip(AnimCollectNormal1);
            phaseTimer = 0.667f; // 8f @ 12 FPS
            return;
        }

        if (displayData.acquireStyle == AbilityAcquireStyle.CrystalSurge)
        {
            // Mines_31 Inspect: Collect SD 1 (4f) -> direct to Blast/Collect SD 2
            PlayClip(AnimCollectSurge1);
            phaseTimer = 0.65f;
            return;
        }

        if (displayData.acquireStyle == AbilityAcquireStyle.ShadowCloak)
        {
            // Abyss_10 Get Shadow Dash: burst void particles while kneeling
            SpawnConvergingOrbs(90, 1.0f, 2.2f, forceVoid: true);
            EventBus.Publish(new CameraShakeEvent(CameraShakeCue.Small));
            PlayClip(AnimCollectNormal1);
            phaseTimer = 0.667f;
            return;
        }

        // Ruins1_24 Get Quake parity: burst ALL 136 orbs at t=0 with idleTime 2.5..4.5s
        SpawnConvergingOrbs(136, 2.5f, 4.5f, forceVoid: isVoidUpgrade);
        EventBus.Publish(new CameraShakeEvent(CameraShakeCue.Small));

        if (rb != null) rb.gravityScale = 0f;
        PlayClip(AnimCollectMagical1);
        phaseTimer = 3.0f; // Ruins1_24 Start Wait = 3.0s
    }

    private void EnterAbsorbOrbsPhase()
    {
        currentPhase = Phase.AbsorbOrbs;
        phaseTimer = 2.0f; // Ruins1_24 Rumble Wait = 2.0s (total 5.0s for 2.5..4.5s orbs to converge)
        subLoopSwitched = false;
        subLoopTimer = 0f;

        EventBus.Publish(new CameraShakeEvent(CameraShakeCue.Small));

        switch (displayData.acquireStyle)
        {
            case AbilityAcquireStyle.MagicalSpell:
            case AbilityAcquireStyle.SeraphWings:
                PlayClip(AnimCollectMagical2Intro); // f0..3 @ 12 FPS -> loop f4..10
                subLoopTimer = 0.333f;
                break;
            case AbilityAcquireStyle.VoidScream:
                // Abyss_12: keep smooth continuous levitation pose without excessive clip switching
                subLoopSwitched = true;
                break;
            case AbilityAcquireStyle.ShadowCloak:
                phaseTimer = 2.2f;
                subLoopSwitched = true;
                PlayClip(AnimCollectNormal2);
                break;
            default:
                subLoopSwitched = true;
                PlayClip(AnimCollectNormal2);
                break;
        }
    }

    private void SpawnConvergingOrbs(int totalOrbs, float minIdleTime, float maxIdleTime, bool forceVoid)
    {
        GameObject orbPrefab = player.SpellGetOrbVfxPrefab;
        if (orbPrefab == null || !PoolManager.HasInstance) return;

        PoolManager.Instance.Prewarm(orbPrefab, totalOrbs + 8);

        Vector3 origin = (pickupOrigin.sqrMagnitude > 0.0001f) ? pickupOrigin : player.transform.position;
        Color tint = displayData.orbTintColor.a > 0.01f ? displayData.orbTintColor : Color.white;

        for (int i = 0; i < totalOrbs; i++)
        {
            Vector3 spawnPos = origin + new Vector3(
                UnityEngine.Random.Range(-0.1f, 0.1f),
                UnityEngine.Random.Range(-0.2f, 0.2f),
                0f);

            GameObject instance = PoolManager.Instance.Spawn(orbPrefab, spawnPos, Quaternion.identity);
            if (instance != null && instance.TryGetComponent(out SpellGetOrbVFX orb))
            {
                float idleTime = UnityEngine.Random.Range(minIdleTime, maxIdleTime) / speedMultiplier;
                orb.Configure(player.transform, tint, idleTime, forceVoid, player.AcquireOrbPickupCue, allowAudio: true);
            }
        }
    }

    private void EnterClimaxPhase()
    {
        currentPhase = Phase.ClimaxClip;

        if (player.AcquireFinalBoomCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.Play2D(player.AcquireFinalBoomCue);
        }

        Color flash = isVoidUpgrade
            ? new Color(0.95f, 0.35f, 0.45f, 1f)
            : (displayData.flashColor.a > 0.01f ? displayData.flashColor : Color.white);
        EventBus.Publish(new AbilityAcquireFlashEvent(flash, isVoidUpgrade ? 0.56f : 0.78f, 0.45f));
        EventBus.Publish(new CameraShakeEvent(CameraShakeCue.Average));

        switch (displayData.acquireStyle)
        {
            case AbilityAcquireStyle.MagicalSpell:
            case AbilityAcquireStyle.SeraphWings:
                PlayClip(AnimCollectMagical3b);
                phaseTimer = 0.50f; // 6f @ 12 FPS
                break;

            case AbilityAcquireStyle.CrystalSurge:
                SpawnConvergingOrbs(60, 0.35f, 0.85f, forceVoid: false);
                PlayClip(AnimCollectSurge2);
                phaseTimer = 0.583f; // 7f @ 12 FPS (Hero Back)
                break;

            case AbilityAcquireStyle.VoidScream:
                PlayClip(AnimCollectVoidTempest);
                phaseTimer = 0.917f; // 11f @ 12 FPS
                break;

            default:
                // NormalItem / ShadowCloak Flash: kneel in CollectNormal2 briefly before popup
                if (displayData.acquireStyle == AbilityAcquireStyle.NormalItem
                    && player.ItemGetBurstVfxPrefab != null
                    && PoolManager.HasInstance)
                {
                    PoolManager.Instance.Spawn(player.ItemGetBurstVfxPrefab, player.transform.position, Quaternion.identity);
                }
                PlayClip(AnimCollectNormal2);
                phaseTimer = 0.55f;
                break;
        }
    }

    private void EnterFallToGroundPhase()
    {
        currentPhase = Phase.FallToGround;
        phaseTimer = 1.25f;
        if (rb != null)
        {
            rb.gravityScale = savedGravityScale;
            rb.linearVelocity = new Vector2(0f, -2f);
        }
        if (anim != null)
        {
            anim.SetBool("isMidAir", true);
            anim.SetFloat("yVelocity", -2f);
            anim.Play(AnimJumpFall, 0, 0f);
        }
    }

    private void EnterLandPhase()
    {
        currentPhase = Phase.LandClip;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (anim != null) anim.SetBool("isMidAir", false);

        if (displayData.acquireStyle == AbilityAcquireStyle.SeraphWings)
        {
            PlayClip(AnimCollectSeraphLand);
            phaseTimer = 0.583f; // 7f @ 12 FPS
        }
        else if (displayData.acquireStyle == AbilityAcquireStyle.CrystalSurge)
        {
            PlayClip(AnimCollectSurge4);
            phaseTimer = 2.083f; // 25f @ 12 FPS (Land kneel)
        }
        else if (displayData.acquireStyle == AbilityAcquireStyle.VoidScream)
        {
            PlayClip(AnimCollectNormal2);
            phaseTimer = 0.35f;
        }
        else
        {
            PlayClip(AnimCollectNormal2);
            phaseTimer = 0.08f;
        }
    }

    private void UnlockAndShowPopup()
    {
        if (rb != null) rb.linearVelocity = Vector2.zero;

        player.abilities?.UnlockAbility(targetAbilityId);
        onUnlockedCallback?.Invoke();
        onUnlockedCallback = null;

        if (skipPopupForTest || !EventBus.HasSubscribers<AbilityAcquirePopupRequestedEvent>())
        {
            popupClosedReceived = true;
            EnterStandUpPhase();
            return;
        }

        currentPhase = Phase.WaitPopup;
        EventBus.Publish(new AbilityAcquirePopupRequestedEvent(targetAbilityId, displayData));
    }

    private void OnPopupClosed(AbilityAcquirePopupClosedEvent evt)
    {
        if (evt.AbilityId == targetAbilityId)
        {
            popupClosedReceived = true;
        }
    }

    private void EnterStandUpPhase()
    {
        currentPhase = Phase.StandUpClip;
        PlayClip(AnimCollectNormal3);
        phaseTimer = 0.417f;
    }

    private void PlayClip(int stateHash)
    {
        if (anim != null)
        {
            anim.Play(stateHash, 0, 0f);
        }
    }
}
