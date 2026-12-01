using System;
using System.Collections;
using UnityEngine;
using Lumenfall.Core;

public class Player_Health : Entity_Health, IHealable
{
    [Header("Mask Details")]
    [SerializeField] private int maxMasks = 5;
    [SerializeField] private int currentMasks;
    [SerializeField] private int heavyDamageThreshold = 2;

    [Header("I-Frames (Invulnerability)")]
    [SerializeField] private float invincibilityDuration = 1.5f;
    private bool isInvincible;
    private bool isSpellInvincible;
    private SpriteRenderer sr;

    protected override void Awake()
    {
        base.Awake();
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

    public int CurrentMasks => currentMasks;
    public int MaxMasks => maxMasks;
    public bool CanHeal() => currentMasks < maxMasks && !isDead;
    public bool IsInvincible => isInvincible || isSpellInvincible;

    public void SetInvincible(bool value)
    {
        isSpellInvincible = value;
    }

    public override void TakeDamage(float damage, Transform damageDealer)
    {
        if (isDead || isInvincible || isSpellInvincible) return;

        base.TakeDamage(damage, damageDealer);

        if (!isDead)
        {
            StartCoroutine(InvincibilityCo());
        }
    }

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

    public void Heal(int maskAmount)
    {
        if (isDead || currentMasks >= maxMasks) return;

        currentMasks = Mathf.Min(currentMasks + maskAmount, maxMasks);
        EventBus.Publish(new PlayerHealthChangedEvent(currentMasks, maxMasks, true));
    }

    // Applies environmental hazard damage, bypassing combat and spell i-frames so diving into spikes cannot stall.
    // Returns true if the player survived and should respawn; false if fatal or already dead.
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

    // Grants post-hazard invincibility frames after returning to a safe respawn marker.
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

    protected override void Die()
    {
        StopAllCoroutines();
        if (sr != null)
        {
            sr.enabled = true;
        }

        base.Die();
    }

    protected override bool IsHeavyDamage(float damage) => damage >= heavyDamageThreshold;
}
