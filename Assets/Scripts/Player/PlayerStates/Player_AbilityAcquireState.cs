using System;
using System.Collections;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Full modded ability-acquire sequence matching export_alt's collect flows:
/// locks input/physics, plays modded collect animations, spawns converging <see cref="SpellGetOrbVFX"/> orbs,
/// unlocks the ability on <see cref="Player_Abilities"/>, presents the popup, and stands up cleanly.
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
    private static readonly int AnimCollectStandToIdle = Animator.StringToHash("CollectStandToIdle");
    private static readonly int AnimCollectMagical1 = Animator.StringToHash("CollectMagical1");
    private static readonly int AnimCollectMagical2 = Animator.StringToHash("CollectMagical2");
    private static readonly int AnimCollectMagical3 = Animator.StringToHash("CollectMagical3");
    private static readonly int AnimCollectMagicalFall = Animator.StringToHash("CollectMagicalFall");
    private static readonly int AnimCollectMagicalLand = Animator.StringToHash("CollectMagicalLand");
    private static readonly int AnimCollectSeraphLand = Animator.StringToHash("CollectSeraphLand");
    private static readonly int AnimCollectSurge1 = Animator.StringToHash("CollectSurge1");
    private static readonly int AnimCollectSurge2 = Animator.StringToHash("CollectSurge2");
    private static readonly int AnimCollectSurge3 = Animator.StringToHash("CollectSurge3");
    private static readonly int AnimCollectSurge4 = Animator.StringToHash("CollectSurge4");
    private static readonly int AnimCollectVoidTempest = Animator.StringToHash("CollectVoidTempest");

    private AbilityId targetAbilityId;
    private AbilityDisplayData displayData;
    private Vector3 pickupOrigin;
    private Action onUnlockedCallback;
    private bool skipPopupForTest;
    private float speedMultiplier = 1f;

    private Phase currentPhase;
    private float phaseTimer;
    private float savedGravityScale;
    private Vector3 startPosition;
    private float targetLevitateY;
    private bool popupClosedReceived;
    private bool subscribedPopupClosed;
    private int orbsSpawned;
    private float orbSpawnIntervalTimer;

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
    }

    public override void Enter()
    {
        base.Enter();

        player.bladeArts?.CancelCharge();
        player.ResetLook();
        player.ResetFallTimer();
        player.SetVelocity(0f, 0f);

        savedGravityScale = rb != null ? rb.gravityScale : 4.5f;
        startPosition = player.transform.position;
        targetLevitateY = startPosition.y + 1.35f;
        popupClosedReceived = false;
        orbsSpawned = 0;
        orbSpawnIntervalTimer = 0f;

        if (Mathf.Abs(pickupOrigin.x - player.transform.position.x) > 0.08f)
        {
            player.HandleFlip(pickupOrigin.x - player.transform.position.x);
        }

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
        }
    }

    public override void Update()
    {
        base.Update();

        float dt = Time.deltaTime * speedMultiplier;
        phaseTimer -= dt;

        switch (currentPhase)
        {
            case Phase.StartClip:
                if (IsLevitatingStyle() && rb != null)
                {
                    rb.gravityScale = 0f;
                    rb.linearVelocity = Vector2.zero;
                    float t = 1f - Mathf.Clamp01(phaseTimer / 0.48f);
                    Vector3 p = player.transform.position;
                    p.y = Mathf.Lerp(startPosition.y, targetLevitateY, t * t * (3f - 2f * t));
                    player.transform.position = p;
                }

                if (phaseTimer <= 0f)
                {
                    EnterAbsorbOrbsPhase();
                }
                break;

            case Phase.AbsorbOrbs:
                UpdateOrbSpawning(dt);
                if (phaseTimer <= 0f)
                {
                    EnterClimaxPhase();
                }
                break;

            case Phase.ClimaxClip:
                if (phaseTimer <= 0f)
                {
                    if (IsLevitatingStyle())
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
            || displayData.acquireStyle == AbilityAcquireStyle.SeraphWings;
    }

    private void PlayStartPhase()
    {
        currentPhase = Phase.StartClip;

        if (anim != null) anim.speed = speedMultiplier;

        SoundCue startCue = player.AcquireNormalStartCue;
        if (targetAbilityId == AbilityId.UmbralVeil && player.AcquireShadowStartCue.IsValid)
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

        switch (displayData.acquireStyle)
        {
            case AbilityAcquireStyle.MagicalSpell:
            case AbilityAcquireStyle.SeraphWings:
                if (rb != null) rb.gravityScale = 0f;
                PlayClip(AnimCollectMagical1);
                phaseTimer = 0.48f;
                break;

            case AbilityAcquireStyle.CrystalSurge:
                PlayClip(AnimCollectSurge1);
                phaseTimer = 0.35f;
                break;

            case AbilityAcquireStyle.VoidScream:
                PlayClip(AnimCollectVoidTempest);
                phaseTimer = 0.45f;
                break;

            default:
                PlayClip(AnimCollectNormal1);
                phaseTimer = 0.55f;
                break;
        }
    }

    private void EnterAbsorbOrbsPhase()
    {
        currentPhase = Phase.AbsorbOrbs;
        phaseTimer = 1.05f;
        orbsSpawned = 0;
        orbSpawnIntervalTimer = 0f;

        EventBus.Publish(new CameraShakeEvent(CameraShakeCue.Small));

        switch (displayData.acquireStyle)
        {
            case AbilityAcquireStyle.MagicalSpell:
            case AbilityAcquireStyle.SeraphWings:
                PlayClip(AnimCollectMagical2);
                break;
            case AbilityAcquireStyle.CrystalSurge:
                PlayClip(AnimCollectSurge2);
                break;
            case AbilityAcquireStyle.VoidScream:
                // Void tempest uses single 11-frame sequence; let climax hold naturally.
                break;
            default:
                PlayClip(AnimCollectNormal2);
                break;
        }
    }

    private void UpdateOrbSpawning(float dt)
    {
        const int totalOrbs = 18;
        if (orbsSpawned >= totalOrbs) return;

        orbSpawnIntervalTimer -= dt;
        if (orbSpawnIntervalTimer > 0f) return;

        orbSpawnIntervalTimer = 0.042f;
        SpawnConvergingOrb();
        orbsSpawned++;

        if (displayData.acquireStyle == AbilityAcquireStyle.CrystalSurge && orbsSpawned == 10)
        {
            PlayClip(AnimCollectSurge3);
        }
    }

    private void SpawnConvergingOrb()
    {
        GameObject orbPrefab = player.SpellGetOrbVfxPrefab;
        if (orbPrefab == null) return;

        Vector3 spawnPos = pickupOrigin == Vector3.zero ? player.transform.position : pickupOrigin;
        spawnPos += new Vector3(UnityEngine.Random.Range(-0.2f, 0.2f), UnityEngine.Random.Range(-0.2f, 0.2f), 0f);

        GameObject instance = PoolManager.HasInstance
            ? PoolManager.Instance.Spawn(orbPrefab, spawnPos, Quaternion.identity)
            : UnityEngine.Object.Instantiate(orbPrefab, spawnPos, Quaternion.identity);

        if (instance != null && instance.TryGetComponent(out SpellGetOrbVFX orb))
        {
            Color tint = displayData.orbTintColor.a > 0.01f ? displayData.orbTintColor : Color.white;
            float floatDuration = UnityEngine.Random.Range(0.25f, 0.55f) / speedMultiplier;
            orb.Configure(player.transform, tint, floatDuration, player.AcquireOrbPickupCue, allowAudio: true);
        }
    }

    private void EnterClimaxPhase()
    {
        currentPhase = Phase.ClimaxClip;

        if (player.AcquireFinalBoomCue.IsValid && AudioManager.HasInstance)
        {
            AudioManager.Instance.Play2D(player.AcquireFinalBoomCue);
        }
        EventBus.Publish(new CameraShakeEvent(CameraShakeCue.Average));

        switch (displayData.acquireStyle)
        {
            case AbilityAcquireStyle.MagicalSpell:
            case AbilityAcquireStyle.SeraphWings:
                PlayClip(AnimCollectMagical3);
                phaseTimer = 0.58f;
                break;

            case AbilityAcquireStyle.CrystalSurge:
                PlayClip(AnimCollectSurge4);
                phaseTimer = 1.15f;
                break;

            case AbilityAcquireStyle.VoidScream:
                phaseTimer = 0.50f;
                break;

            default:
                PlayClip(AnimCollectNormal3);
                phaseTimer = 0.42f;
                break;
        }
    }

    private void EnterFallToGroundPhase()
    {
        currentPhase = Phase.FallToGround;
        phaseTimer = 1.1f;
        if (rb != null)
        {
            rb.gravityScale = savedGravityScale;
            rb.linearVelocity = new Vector2(0f, -2f);
        }
        PlayClip(AnimCollectMagicalFall);
    }

    private void EnterLandPhase()
    {
        currentPhase = Phase.LandClip;
        if (rb != null) rb.linearVelocity = Vector2.zero;

        if (displayData.acquireStyle == AbilityAcquireStyle.SeraphWings)
        {
            PlayClip(AnimCollectSeraphLand);
            phaseTimer = 0.50f;
        }
        else
        {
            PlayClip(AnimCollectMagicalLand);
            phaseTimer = 0.25f;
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
        if (displayData.acquireStyle == AbilityAcquireStyle.NormalItem)
        {
            PlayClip(AnimCollectStandToIdle);
            phaseTimer = 0.48f;
        }
        else
        {
            phaseTimer = 0.15f;
        }
    }

    private void PlayClip(int stateHash)
    {
        if (anim != null)
        {
            anim.Play(stateHash, 0, 0f);
        }
    }
}
