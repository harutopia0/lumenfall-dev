using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Breakable floor matching export_alt Quake Floor + quake_floor_shake:
/// subtle jitter + crumbling pebbles + rumble loop when walked on, and Solid <-> Transient
/// trigger switching during Starfall plunge so the player crashes straight through.
/// </summary>
public class BreakableFloor : BreakableSurfaceBase
{
    [Header("Walk Shake Telegraph (export_alt quake_floor_shake)")]
    [SerializeField] private bool enableWalkShake = true;
    [SerializeField] private Transform shakeVisualTarget;
    [SerializeField] private float jitterMagnitude = 0.04f;
    [SerializeField] private float shakeMoveSpeedThreshold = 0.2f;
    [SerializeField] private float shakeCooldownDuration = 0.12f;
    [SerializeField] private ParticleSystem crumbleParticles;
    [SerializeField] private AudioSource crumbleAudioSource;

    private Rigidbody2D standingPlayerRb;
    private Vector3 shakeStartLocalPos;
    private float shakeCooldownTimer;
    private bool isPlayerStanding;
    private bool isTransient;
    private bool isShaking;
    private int playerLayer = -1;

    public bool IsTransient => isTransient;
    public bool IsShaking => isShaking;

    private void Reset()
    {
        breakRequirement = BreakRequirement.StarfallT1OrHigher;
        breakCameraShake = CameraShakeCue.Big;
    }

    protected override void Awake()
    {
        base.Awake();
        playerLayer = LayerMask.NameToLayer("Player");

        if (shakeVisualTarget == null && activeVisualRoot != null)
        {
            shakeVisualTarget = activeVisualRoot.transform;
        }

        if (shakeVisualTarget != null)
        {
            shakeStartLocalPos = shakeVisualTarget.localPosition;
        }

        if (crumbleParticles != null)
        {
            var emission = crumbleParticles.emission;
            emission.enabled = false;
        }
    }

    private void OnEnable()
    {
        EventBus.Subscribe<StarfallPlungeStateChangedEvent>(OnStarfallPlungeStateChanged);

        if (!IsBroken && Player_StarfallPlungeState.IsAnyPlayerPlunging)
        {
            ApplyPlungeState(true, Player_StarfallPlungeState.ActivePlungeTier);
        }
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<StarfallPlungeStateChangedEvent>(OnStarfallPlungeStateChanged);
        SetTransient(false);
        StopShakeImmediate();
        isPlayerStanding = false;
        standingPlayerRb = null;
    }

    private void Update()
    {
        if (IsBroken || !enableWalkShake || isTransient || !isPlayerStanding || standingPlayerRb == null)
        {
            if (isShaking)
            {
                StopShakeImmediate();
            }
            return;
        }

        if (Mathf.Abs(standingPlayerRb.linearVelocity.x) > shakeMoveSpeedThreshold)
        {
            shakeCooldownTimer = shakeCooldownDuration;
            SetShaking(true);
            ApplyJitterOffset();
        }
        else if (shakeCooldownTimer > 0f)
        {
            shakeCooldownTimer -= Time.deltaTime;
            if (shakeCooldownTimer > 0f)
            {
                ApplyJitterOffset();
            }
            else
            {
                StopShakeImmediate();
            }
        }
    }

    public override BreakHitResult TryHit(in BreakHitInfo hit)
    {
        if (IsBroken) return BreakHitResult.Ignored;
        if (!BreakRequirementUtility.Matches(breakRequirement, hit.Source, hit.SpellTier))
        {
            return BreakHitResult.Rejected;
        }

        ExecuteBreak(hit.HitPoint, hit.HitDirection, hit.Source);
        return BreakHitResult.Broken;
    }

    private void OnStarfallPlungeStateChanged(StarfallPlungeStateChangedEvent evt)
    {
        ApplyPlungeState(evt.IsPlunging, evt.ActiveTier);
    }

    private void ApplyPlungeState(bool isPlunging, Player_Abilities.SpellTier activeTier)
    {
        if (IsBroken) return;
        bool shouldBeTransient = isPlunging
            && BreakRequirementUtility.Matches(breakRequirement, BreakAttackSource.StarfallPlunge, activeTier);
        SetTransient(shouldBeTransient);
    }

    private void SetTransient(bool transient)
    {
        isTransient = transient;
        if (transient)
        {
            StopShakeImmediate();
        }

        if (solidColliders == null) return;
        for (int i = 0; i < solidColliders.Length; i++)
        {
            if (solidColliders[i] != null)
            {
                solidColliders[i].isTrigger = transient;
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandleTransientTrigger(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        HandleTransientTrigger(other);
    }

    private void HandleTransientTrigger(Collider2D other)
    {
        if (IsBroken || !isTransient || !IsPlayerCollider(other)) return;
        ExecuteBreak(other.bounds.center, Vector2.down, BreakAttackSource.StarfallPlunge);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        UpdateStandingPlayer(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        UpdateStandingPlayer(collision);
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (!IsPlayerCollider(collision.collider)) return;
        isPlayerStanding = false;
        standingPlayerRb = null;
        StopShakeImmediate();
    }

    private void UpdateStandingPlayer(Collision2D collision)
    {
        if (IsBroken || !enableWalkShake || !IsPlayerCollider(collision.collider)) return;

        bool standingOnTop = false;
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y < -0.4f)
            {
                standingOnTop = true;
                break;
            }
        }

        if (!standingOnTop && solidColliders != null && solidColliders.Length > 0 && solidColliders[0] != null)
        {
            standingOnTop = collision.collider.bounds.center.y > solidColliders[0].bounds.center.y;
        }

        if (standingOnTop)
        {
            isPlayerStanding = true;
            standingPlayerRb = collision.collider.GetComponentInParent<Rigidbody2D>();
        }
        else
        {
            isPlayerStanding = false;
            standingPlayerRb = null;
        }
    }

    private void SetShaking(bool shaking)
    {
        if (isShaking == shaking) return;
        isShaking = shaking;

        if (crumbleParticles != null)
        {
            var emission = crumbleParticles.emission;
            emission.enabled = shaking;
        }

        if (crumbleAudioSource != null)
        {
            if (shaking)
            {
                if (!crumbleAudioSource.isPlaying && crumbleAudioSource.clip != null)
                {
                    crumbleAudioSource.Play();
                }
            }
            else if (crumbleAudioSource.isPlaying)
            {
                crumbleAudioSource.Stop();
            }
        }
    }

    private void ApplyJitterOffset()
    {
        if (shakeVisualTarget == null) return;
        Vector2 offset = new Vector2(
            Random.Range(-jitterMagnitude, jitterMagnitude),
            Random.Range(-jitterMagnitude, jitterMagnitude));
        shakeVisualTarget.localPosition = shakeStartLocalPos + (Vector3)offset;
    }

    private void StopShakeImmediate()
    {
        shakeCooldownTimer = 0f;
        SetShaking(false);
        if (shakeVisualTarget != null)
        {
            shakeVisualTarget.localPosition = shakeStartLocalPos;
        }
    }

    protected override void OnBrokenStateApplied(bool immediate)
    {
        SetTransient(false);
        StopShakeImmediate();
        isPlayerStanding = false;
        standingPlayerRb = null;
    }

    private bool IsPlayerCollider(Collider2D other)
    {
        if (other == null) return false;
        if (other.GetComponentInParent<Player>() != null) return true;
        if (other.CompareTag("Player")) return true;
        return playerLayer >= 0 && other.gameObject.layer == playerLayer;
    }
}
