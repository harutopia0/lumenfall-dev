using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Owns player spell configuration, SOUL consumption, and spell projectile/VFX triggers.
/// </summary>
public class Player_Spells : MonoBehaviour
{
    /// <summary>
    /// Supported directional cast spells selected by vertical movement input.
    /// </summary>
    public enum SpellCastType
    {
        Fireball,
        Scream,
        DesolateDive
    }

    [Header("Spell Details")]
    [Tooltip("SOUL required and consumed when casting a spell.")]
    [SerializeField] private int spellSoulCost = 33;

    [SerializeField] private GameObject fireballPrefab;
    [SerializeField] private Vector3 fireballOffset = Vector3.zero;

    [Header("Desolate Dive Details")]
    [SerializeField] private float diveHopForce = 9.5f;
    [SerializeField] private float diveHopDuration = 0.12f;
    [SerializeField] private float diveAnticDuration = 0.28f;
    [SerializeField] private float diveFallSpeed = -38f;
    [SerializeField] private float diveFallDamage = 15f;
    [SerializeField] private Vector2 diveFallHitboxOffset = new Vector2(0f, -0.4f);
    [SerializeField] private Vector2 diveFallHitboxSize = new Vector2(1.2f, 1.2f);
    [SerializeField] private LayerMask whatIsEnemy;
    [SerializeField] private LayerMask whatIsBreakable;

    /// <summary>Gets the configured SOUL cost per spell cast.</summary>
    public int SpellSoulCost => spellSoulCost;

    /// <summary>Gets initial upward hop velocity for grounded Desolate Dive starts.</summary>
    public float DiveHopForce => diveHopForce;

    /// <summary>Gets the grounded Desolate Dive hop duration in seconds.</summary>
    public float DiveHopDuration => diveHopDuration;

    /// <summary>Gets total Desolate Dive anticipation hover duration in seconds.</summary>
    public float DiveAnticDuration => diveAnticDuration;

    /// <summary>Gets downward plummet velocity during Desolate Dive.</summary>
    public float DiveFallSpeed => diveFallSpeed;

    /// <summary>Gets enemy contact damage dealt during Desolate Dive descent.</summary>
    public float DiveFallDamage => diveFallDamage;

    /// <summary>Gets overlap hitbox offset relative to player center while diving.</summary>
    public Vector2 DiveFallHitboxOffset => diveFallHitboxOffset;

    /// <summary>Gets overlap hitbox size while diving.</summary>
    public Vector2 DiveFallHitboxSize => diveFallHitboxSize;

    /// <summary>Gets layer mask matching enemy damageable targets during Dive.</summary>
    public LayerMask WhatIsEnemy => whatIsEnemy;

    /// <summary>Gets layer mask matching breakable floors shattered by Dive impact.</summary>
    public LayerMask WhatIsBreakable => whatIsBreakable;

    private Entity entity;
    private Player_Soul soul;
    private Player_VFX playerVfx;
    private Rigidbody2D rb;

    private void Awake()
    {
        entity = GetComponent<Entity>();
        soul = GetComponent<Player_Soul>();
        playerVfx = GetComponent<Player_VFX>();
        rb = GetComponent<Rigidbody2D>();
    }

    /// <summary>
    /// Validates and deducts spell SOUL cost, returning the directional spell type to enter via FSM.
    /// </summary>
    /// <param name="moveInput">Current directional input vector selecting Scream, Dive, or Fireball.</param>
    /// <param name="spellType">Resolved <see cref="SpellCastType"/> when SOUL is sufficient.</param>
    /// <returns><c>true</c> if SOUL was available and consumed; otherwise <c>false</c>.</returns>
    public bool TryConsumeSpell(Vector2 moveInput, out SpellCastType spellType)
    {
        spellType = SpellCastType.Fireball;
        if (soul != null && !soul.HasEnoughSoul(spellSoulCost))
        {
            return false;
        }

        soul?.ConsumeSoul(spellSoulCost);

        if (moveInput.y > 0.5f)
        {
            spellType = SpellCastType.Scream;
        }
        else if (moveInput.y < -0.5f)
        {
            spellType = SpellCastType.DesolateDive;
        }

        return true;
    }

    /// <summary>
    /// Spawns the upward Howling Wraiths Scream burst VFX.
    /// </summary>
    public void TriggerScreamCast()
    {
        playerVfx.PlayScreamVfx();
    }

    /// <summary>
    /// Spawns the Desolate Dive landing shockwave instance.
    /// </summary>
    /// <returns>The spawned shockwave GameObject, or <c>null</c> when the prefab is unassigned.</returns>
    public GameObject TriggerDiveShockwave()
    {
        return playerVfx.PlayDiveShockwaveVfx();
    }

    /// <summary>
    /// Checks an overlap box directly beneath the player and breaks matching breakable floor colliders.
    /// </summary>
    public void CheckAndBreakFloor()
    {
        if (whatIsBreakable == 0) return;

        Vector2 checkCenter = (Vector2)transform.position + new Vector2(0f, -0.6f);
        Vector2 checkSize = new Vector2(1.5f, 0.8f);
        Collider2D[] breakables = Physics2D.OverlapBoxAll(checkCenter, checkSize, 0f, whatIsBreakable);
        foreach (var col in breakables)
        {
            IBreakable breakable = col.GetComponent<IBreakable>();
            breakable?.Break(col.bounds.center, Vector2.down);
        }
    }

    /// <summary>
    /// Spawns the Fireball muzzle flash VFX whose animation event fires the projectile.
    /// </summary>
    public void TriggerFireballCast()
    {
        playerVfx.PlayFireballMuzzleVfx();
    }

    /// <summary>
    /// Spawns a pooled Fireball projectile and applies horizontal cast recoil to the player rigidbody.
    /// </summary>
    public void SpawnFireballProjectile()
    {
        if (fireballPrefab == null || entity == null) return;

        Vector3 spawnPos = transform.position + new Vector3(fireballOffset.x * entity.facingDir, fireballOffset.y, fireballOffset.z);
        GameObject fireball = PoolManager.HasInstance
            ? PoolManager.Instance.Spawn(fireballPrefab, spawnPos, Quaternion.identity)
            : Instantiate(fireballPrefab, spawnPos, Quaternion.identity);

        Fireball_Projectile proj = fireball.GetComponent<Fireball_Projectile>();
        proj?.Initialize(entity.facingDir);

        if (rb != null)
        {
            float recoilSpeed = entity.groundDetected ? 4f : 5.5f;
            rb.linearVelocity = new Vector2(-entity.facingDir * recoilSpeed, 0f);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Entity targetEntity = entity != null ? entity : GetComponent<Entity>();
        int dir = targetEntity != null && targetEntity.facingDir != 0 ? targetEntity.facingDir : -1;

        Gizmos.color = Color.cyan;
        Vector3 fbPos = transform.position + new Vector3(fireballOffset.x * dir, fireballOffset.y, fireballOffset.z);
        Gizmos.DrawWireSphere(fbPos, 0.15f);

        Gizmos.color = Color.magenta;
        Gizmos.DrawWireCube((Vector2)transform.position + diveFallHitboxOffset, diveFallHitboxSize);
    }
}
