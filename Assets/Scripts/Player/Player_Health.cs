using System;
using System.Collections;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Manages player health masks, combat and hazard invulnerability, healing, and health UI events.
/// </summary>
public class Player_Health : Entity_Health, IHealable
{
    [Header("Mask Details")]
    [SerializeField] private int maxMasks = 5;
    [SerializeField] private int currentMasks;
    [SerializeField] private int heavyDamageThreshold = 2;

    [Header("I-Frames (Invulnerability)")]
    [SerializeField] private float invincibilityDuration = 1.5f;

    [Header("Hit Impact Feedback")]
    [SerializeField] private float normalHitCameraTrauma = 0.25f;
    [SerializeField] private float heavyHitCameraTrauma = 0.6f;
    [SerializeField] private float normalHitStopDuration = 0.06f;
    [SerializeField] private float heavyHitStopDuration = 0.16f;

    private bool isInvincible;
    private bool isSpellInvincible;
    private bool isUmbralVeilInvincible;
    private float postSpellInvulnTimer;
    private bool externalInvincible;
    private SpriteRenderer sr;

    /// <summary>
    /// Raised immediately after non-fatal combat damage is applied to the player.
    /// </summary>
    public event Action OnDamaged;

    /// <summary>
    private Player ownerPlayer;

    /// Initializes sprite renderer reference, base health state, and starting masks.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();
        ownerPlayer = GetComponent<Player>();
        sr = GetComponentInChildren<SpriteRenderer>();
        currentMasks = 5;
    }

    private void OnEnable()
    {
        EventBus.Subscribe<HudRefreshRequestedEvent>(OnHudRefreshRequested);
        EventBus.Publish(new PlayerHealthChangedEvent(currentMasks, maxMasks, true));
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<HudRefreshRequestedEvent>(OnHudRefreshRequested);
    }

    private void OnHudRefreshRequested(HudRefreshRequestedEvent _)
    {
        EventBus.Publish(new PlayerHealthChangedEvent(currentMasks, maxMasks, true));
    }

    private void Start()
    {
        EventBus.Publish(new PlayerHealthChangedEvent(currentMasks, maxMasks, true));
    }

    private void Update()
    {
        if (postSpellInvulnTimer > 0f)
        {
            postSpellInvulnTimer = Mathf.Max(0f, postSpellInvulnTimer - Time.deltaTime);
        }
    }

    /// <summary>
    /// Gets the current remaining health masks.
    /// </summary>
    public int CurrentMasks => currentMasks;

    /// <summary>
    /// Gets the maximum health mask capacity.
    /// </summary>
    public int MaxMasks => maxMasks;

    /// <summary>
    /// Returns whether the player is alive and currently below maximum masks.
    /// </summary>
    /// <returns><c>true</c> if healing can restore at least one mask.</returns>
    public bool CanHeal() => currentMasks < maxMasks && !isDead;

    /// <summary>
    /// Gets whether combat, spell, or Umbral Veil invincibility currently blocks incoming hit damage.
    /// </summary>
    public bool IsInvincible =>
        isInvincible
        || isSpellInvincible
        || isUmbralVeilInvincible
        || postSpellInvulnTimer > 0f
        || externalInvincible
        || (ownerPlayer != null && ownerPlayer.IsInSceneTransition);

    /// <summary>Gets whether Umbral Veil shadow-dash invincibility is currently active.</summary>
    public bool IsUmbralVeilInvincible => isUmbralVeilInvincible;

    /// <summary>
    /// Enables or disables external cutscene/roar-lock invincibility independently of spell i-frames.
    /// </summary>
    public void SetExternalInvincible(bool value)
    {
        externalInvincible = value;
    }

    /// <summary>
    /// Enables or disables spell-granted invincibility (for example during Starfall Slam plunge and impact).
    /// </summary>
    /// <param name="value"><c>true</c> to activate spell i-frames; <c>false</c> to clear them.</param>
    public void SetInvincible(bool value)
    {
        isSpellInvincible = value;
    }

    /// <summary>
    /// Enables or disables Umbral Veil dash invincibility against enemy attacks and projectiles.
    /// Environmental hazards continue to bypass this flag via <see cref="ApplyHazardDamage"/>.
    /// </summary>
    public void SetUmbralVeilInvincible(bool value)
    {
        isUmbralVeilInvincible = value;
    }

    /// <summary>
    /// Grants timed post-spell combat invulnerability (e.g., 0.4s after Starfall Slam / Abyssal Cataclysm returns control).
    /// </summary>
    public void GrantPostSpellInvulnerability(float duration)
    {
        postSpellInvulnTimer = Mathf.Max(0f, duration);
    }

    /// <summary>
    /// Clears any active timed post-spell combat invulnerability immediately (e.g., when starting a new spell cast).
    /// </summary>
    public void ClearPostSpellInvulnerability()
    {
        postSpellInvulnTimer = 0f;
    }

    /// <summary>
    /// Applies combat damage if not dead or invincible, triggers damage callbacks, and starts post-hit i-frames.
    /// </summary>
    /// <param name="damage">Incoming damage value.</param>
    /// <param name="damageDealer">Transform of the attacking entity used to compute knockback direction.</param>
    public override void TakeDamage(float damage, Transform damageDealer)
    {
        if (isDead || IsInvincible) return;

        base.TakeDamage(damage, damageDealer);

        if (!isDead)
        {
            bool isHeavy = IsHeavyDamage(damage);
            EventBus.Publish(new CameraShakeEvent(isHeavy ? heavyHitCameraTrauma : normalHitCameraTrauma));
            float hitStopDuration = isHeavy ? heavyHitStopDuration : normalHitStopDuration;
            if (hitStopDuration > 0f)
            {
                EventBus.Publish(new HitStopRequestedEvent(hitStopDuration));
            }

            OnDamaged?.Invoke();
            StartCoroutine(InvincibilityCo());
        }
    }

    /// <summary>
    /// Subtracts mask health based on incoming damage and triggers death if masks reach zero.
    /// </summary>
    /// <param name="damage">Raw incoming damage converted to at least 1 mask.</param>
    protected override void ReduceHp(float damage)
    {
        if (damage <= 0) return;
        int masksToLose = Mathf.Max(1, Mathf.RoundToInt(damage));
        currentMasks -= masksToLose;
        currentMasks = Mathf.Clamp(currentMasks, 0, maxMasks);

        EventBus.Publish(new PlayerHealthChangedEvent(currentMasks, maxMasks, false));

        if (currentMasks <= 0)
        {
            Die();
        }
    }

    /// <summary>
    /// Restores up to <paramref name="maskAmount"/> health masks when alive and below <see cref="MaxMasks"/>.
    /// </summary>
    /// <param name="maskAmount">Number of masks to restore.</param>
    public void Heal(int maskAmount)
    {
        if (isDead || currentMasks >= maxMasks) return;

        currentMasks = Mathf.Min(currentMasks + maskAmount, maxMasks);
        EventBus.Publish(new PlayerHealthChangedEvent(currentMasks, maxMasks, true));
    }

    /// <summary>
    /// Restores all masks when resting at a <see cref="RestBench"/>.
    /// </summary>
    public void HealToFull()
    {
        if (isDead || currentMasks >= maxMasks) return;

        currentMasks = maxMasks;
        EventBus.Publish(new PlayerHealthChangedEvent(currentMasks, maxMasks, true));
    }

    /// <summary>
    /// Resets masks and invincibility flags for a clean new gameplay session.
    /// </summary>
    public void ResetToFullForNewSession()
    {
        StopAllCoroutines();
        isDead = false;
        isInvincible = false;
        isSpellInvincible = false;
        isUmbralVeilInvincible = false;
        postSpellInvulnTimer = 0f;
        currentMasks = maxMasks;
        if (sr != null)
        {
            sr.enabled = true;
        }
        EventBus.Publish(new PlayerHealthChangedEvent(currentMasks, maxMasks, true));
    }

    /// <summary>
    /// Restores a dead player back to full masks, clears active invincibility timers, and notifies HUD subscribers.
    /// </summary>
    public void Revive()
    {
        if (!isDead) return;

        StopAllCoroutines();
        isDead = false;
        isInvincible = false;
        isSpellInvincible = false;
        isUmbralVeilInvincible = false;
        postSpellInvulnTimer = 0f;
        currentMasks = maxMasks;

        if (sr != null)
        {
            sr.enabled = true;
        }

        EventBus.Publish(new PlayerHealthChangedEvent(currentMasks, maxMasks, true));
    }

    /// <summary>
    /// Applies environmental hazard damage, bypassing combat and spell i-frames so diving into spikes cannot stall.
    /// </summary>
    /// <param name="maskAmount">Number of masks deducted by the hazard.</param>
    /// <returns><c>true</c> if the player survived and should respawn; <c>false</c> if fatal or already dead.</returns>
    public bool ApplyHazardDamage(int maskAmount = 1)
    {
        if (isDead || maskAmount <= 0) return false;

        currentMasks = Mathf.Clamp(currentMasks - maskAmount, 0, maxMasks);
        EventBus.Publish(new PlayerHealthChangedEvent(currentMasks, maxMasks, false));

        if (currentMasks <= 0)
        {
            Die();
            return false;
        }

        return true;
    }

    /// <summary>
    /// Grants post-hazard invincibility frames after returning to a safe respawn marker.
    /// </summary>
    public void GrantHazardRespawnInvincibility()
    {
        if (!isDead && gameObject.activeInHierarchy)
        {
            StartCoroutine(InvincibilityCo());
        }
    }

    private IEnumerator InvincibilityCo()
    {
        isInvincible = true;
        yield return new WaitForSeconds(invincibilityDuration);
        isInvincible = false;
    }

    /// <summary>
    /// Halts active invincibility coroutines, ensures sprite visibility, and invokes base entity death.
    /// </summary>
    protected override void Die()
    {
        StopAllCoroutines();
        if (sr != null)
        {
            sr.enabled = true;
        }

        base.Die();
    }

    /// <summary>
    /// Evaluates whether <paramref name="damage"/> qualifies as heavy hit knockback.
    /// </summary>
    /// <param name="damage">Incoming damage amount.</param>
    /// <returns><c>true</c> if <paramref name="damage"/> meets or exceeds <see cref="heavyDamageThreshold"/>.</returns>
    protected override bool IsHeavyDamage(float damage) => damage >= heavyDamageThreshold;
}
