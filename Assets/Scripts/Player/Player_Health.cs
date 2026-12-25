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

    [Header("I-Frames (Invulnerability, export_alt Parity)")]
    [SerializeField] private float invincibilityDuration = 1.3f;

    [Header("Damage Freeze & Recoil (export_alt Parity)")]
    [SerializeField] private float damageFreezeDown = 0.001f;
    [SerializeField] private float damageFreezeWait = 0.25f;
    [SerializeField] private float damageFreezeUp = 0.05f;
    [SerializeField] private float damageFreezeScale = 0.0001f;
    [SerializeField] private Vector2 damageRecoilVelocity = new Vector2(11.5f, 4.5f);
    [SerializeField] private float damageRecoilDuration = 0.16f;
    [SerializeField] private Color invulnPulseColor = Color.white;
    [SerializeField] private float invulnPulseHalfCycle = 0.1f;

    [Header("Hit Impact Feedback")]
    [SerializeField] private float normalHitCameraTrauma = 0.35f;
    [SerializeField] private float heavyHitCameraTrauma = 0.6f;
    [SerializeField] private float normalHitStopDuration = 0.25f;
    [SerializeField] private float heavyHitStopDuration = 0.25f;

    public const int BaseMaxMasks = 5;
    public const int MaxMasksCap = 9;
    public const float DefaultParryInvulnDuration = 0.25f;

    private bool isInvincible;
    private bool isSpellInvincible;
    private bool isUmbralVeilInvincible;
    private float postSpellInvulnTimer;
    private float parryInvulnTimer;
    private bool externalInvincible;
    private float lastDamageFreezeTotal;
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
        maxMasks = Mathf.Clamp(BaseMaxMasks + SceneData.Instance.BonusMaxMasks, BaseMaxMasks, MaxMasksCap);
        currentMasks = maxMasks;
    }

    private void OnEnable()
    {
        EventBus.Subscribe<HudRefreshRequestedEvent>(OnHudRefreshRequested);
        EventBus.Publish(new PlayerHealthChangedEvent(currentMasks, maxMasks, true));
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<HudRefreshRequestedEvent>(OnHudRefreshRequested);
        ownerPlayer?.entityVfx?.StopInvulnerablePulse();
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

        if (parryInvulnTimer > 0f)
        {
            parryInvulnTimer = Mathf.Max(0f, parryInvulnTimer - Time.deltaTime);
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
        || parryInvulnTimer > 0f
        || externalInvincible
        || (ownerPlayer != null && (ownerPlayer.IsInSceneTransition || ownerPlayer.IsAcquiringAbility));

    /// <summary>Gets whether Umbral Veil shadow-dash invincibility is currently active.</summary>
    public bool IsUmbralVeilInvincible => isUmbralVeilInvincible;

    /// <summary>Gets whether <c>export_alt</c> <c>NailParry</c> combat invulnerability is currently active.</summary>
    public bool IsParryInvincible => parryInvulnTimer > 0f;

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
    /// Grants <c>export_alt</c> <c>HeroController.NailParry()</c> combat invulnerability (<c>INVUL_TIME_PARRY = 0.25s</c>).
    /// Blocks enemy combat hits via <see cref="IsInvincible"/>, while environmental hazards bypass via <see cref="ApplyHazardDamage"/>.
    /// </summary>
    public void GrantParryInvulnerability(float duration = DefaultParryInvulnDuration)
    {
        parryInvulnTimer = Mathf.Max(parryInvulnTimer, Mathf.Max(0f, duration));
    }

    /// <summary>
    /// Clears any active nail parry invulnerability (<c>export_alt</c> <c>CancelParryInvuln()</c>).
    /// </summary>
    public void ClearParryInvulnerability()
    {
        parryInvulnTimer = 0f;
    }

    /// <summary>
    /// Applies combat damage if not dead or invincible, triggers damage callbacks, and starts post-hit i-frames.
    /// </summary>
    /// <param name="damage">Incoming damage value.</param>
    /// <param name="damageDealer">Transform of the attacking entity used to compute knockback direction.</param>
    public override void TakeDamage(float damage, Transform damageDealer)
    {
        if (isDead || IsInvincible) return;

        int recoilDir = (damageDealer != null && damageDealer.position.x > transform.position.x) ? -1 : 1;
        bool isHeavy = IsHeavyDamage(damage);
        float freezeWait = isHeavy ? Mathf.Max(damageFreezeWait, heavyHitStopDuration) : damageFreezeWait;
        float totalFreeze = damageFreezeDown + freezeWait + damageFreezeUp;
        lastDamageFreezeTotal = totalFreeze;
        ownerPlayer?.PrepareHurtRecoil(recoilDir, totalFreeze, damageRecoilVelocity, damageRecoilDuration);

        ReduceHp(damage);

        if (!isDead)
        {
            EventBus.Publish(new CameraShakeEvent(CameraShakeCue.Average));
            if (freezeWait > 0f)
            {
                EventBus.Publish(new HitStopRequestedEvent(freezeWait, damageFreezeScale, damageFreezeDown, damageFreezeUp));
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
    /// Increases maximum health mask capacity (up to <see cref="MaxMasksCap"/>), refills masks,
    /// persists the bonus in <see cref="SceneData"/>, and notifies the HUD to play Health Max Up.
    /// </summary>
    public bool AddMaxMask(int amount = 1)
    {
        if (isDead || amount <= 0) return false;
        int nextMax = Mathf.Clamp(maxMasks + amount, BaseMaxMasks, MaxMasksCap);
        if (nextMax == maxMasks)
        {
            HealToFull();
            return false;
        }

        maxMasks = nextMax;
        currentMasks = maxMasks;
        SceneData.Instance.BonusMaxMasks = Mathf.Max(0, maxMasks - BaseMaxMasks);
        EventBus.Publish(new PlayerHealthChangedEvent(currentMasks, maxMasks, true));
        return true;
    }

    /// <summary>
    /// Resets masks and invincibility flags for a clean new gameplay session.
    /// </summary>
    public void ResetToFullForNewSession()
    {
        StopAllCoroutines();
        ownerPlayer?.entityVfx?.StopInvulnerablePulse();
        isDead = false;
        isInvincible = false;
        isSpellInvincible = false;
        isUmbralVeilInvincible = false;
        postSpellInvulnTimer = 0f;
        parryInvulnTimer = 0f;
        lastDamageFreezeTotal = 0f;
        maxMasks = Mathf.Clamp(BaseMaxMasks + SceneData.Instance.BonusMaxMasks, BaseMaxMasks, MaxMasksCap);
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
        ownerPlayer?.entityVfx?.StopInvulnerablePulse();
        isDead = false;
        isInvincible = false;
        isSpellInvincible = false;
        isUmbralVeilInvincible = false;
        postSpellInvulnTimer = 0f;
        parryInvulnTimer = 0f;
        lastDamageFreezeTotal = 0f;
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
        float freezeDelay = lastDamageFreezeTotal > 0f ? lastDamageFreezeTotal : (damageFreezeDown + damageFreezeWait + damageFreezeUp);
        if (freezeDelay > 0f)
        {
            yield return new WaitForSecondsRealtime(freezeDelay);
        }

        if (!isDead)
        {
            ownerPlayer?.entityVfx?.StartInvulnerablePulse(invulnPulseColor, invulnPulseHalfCycle);
        }

        yield return new WaitForSeconds(invincibilityDuration);
        ownerPlayer?.entityVfx?.StopInvulnerablePulse();
        lastDamageFreezeTotal = 0f;
        isInvincible = false;
    }

    /// <summary>
    /// Halts active invincibility coroutines, ensures sprite visibility, and invokes base entity death.
    /// </summary>
    protected override void Die()
    {
        StopAllCoroutines();
        ownerPlayer?.entityVfx?.StopInvulnerablePulse();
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
