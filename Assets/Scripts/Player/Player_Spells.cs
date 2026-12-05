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
    [SerializeField] private float diveHopForce = 11f;
    [SerializeField] private float diveAirLiftForce = 8f;
    [SerializeField] private float diveAnticDeceleration = 0.95f;
    [SerializeField] private float diveAnticDuration = 0.25f;
    [SerializeField] private float diveFallSpeed = -50f;
    [SerializeField] private float diveFallDamage = 15f;
    [SerializeField] private Vector2 diveFallHitboxOffset = new Vector2(0f, -0.46f);
    [SerializeField] private Vector2 diveFallHitboxSize = new Vector2(1.0f, 2.17f);
    [SerializeField] private float divePostLandInvulnDuration = 0.4f;
    [SerializeField] private Vector2 diveBreakFloorBoxSize = new Vector2(1.5f, 0.8f);
    [SerializeField] private Vector2 diveBreakFloorOffset = new Vector2(0f, -0.35f);
    [SerializeField] private LayerMask whatIsEnemy;
    [SerializeField] private LayerMask whatIsBreakable;

    /// <summary>Gets the configured SOUL cost per spell cast.</summary>
    public int SpellSoulCost => spellSoulCost;

    /// <summary>Gets initial upward hop velocity for grounded Desolate Dive starts.</summary>
    public float DiveHopForce => diveHopForce;

    /// <summary>Gets initial upward lift velocity for airborne Desolate Dive starts.</summary>
    public float DiveAirLiftForce => diveAirLiftForce;

    /// <summary>Gets per-50Hz-step exponential vertical deceleration during Dive anticipation.</summary>
    public float DiveAnticDeceleration => diveAnticDeceleration;

    /// <summary>Gets post-landing Dive i-frame duration in seconds.</summary>
    public float DivePostLandInvulnDuration => divePostLandInvulnDuration;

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
    private Player player;
    private Player_Soul soul;
    private Player_VFX playerVfx;
    private Player_Audio playerAudio;
    private Rigidbody2D rb;
    private readonly Collider2D[] breakFloorBuffer = new Collider2D[8];

    private void Awake()
    {
        entity = GetComponent<Entity>();
        player = GetComponent<Player>();
        soul = GetComponent<Player_Soul>();
        playerVfx = GetComponent<Player_VFX>();
        playerAudio = GetComponent<Player_Audio>();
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
    /// <param name="groundSurfaceY">Optional exact ground surface Y to anchor the shockwave flush with the floor.</param>
    /// <returns>The spawned shockwave GameObject, or <c>null</c> when the prefab is unassigned.</returns>
    public GameObject TriggerDiveShockwave(float? groundSurfaceY = null)
    {
        return playerVfx.PlayDiveShockwaveVfx(groundSurfaceY);
    }

    /// <summary>
    /// Checks an overlap box directly beneath the player's feet and breaks matching breakable floor colliders.
    /// </summary>
    public void CheckAndBreakFloor()
    {
        if (whatIsBreakable == 0) return;

        Vector2 feetBase = player != null ? (Vector2)player.GetFeetPosition() : (Vector2)transform.position;
        Vector2 checkCenter = feetBase + diveBreakFloorOffset;
        ContactFilter2D filter = new ContactFilter2D
        {
            useTriggers = Physics2D.queriesHitTriggers,
            useLayerMask = true
        };
        filter.SetLayerMask(whatIsBreakable);

        int count = Physics2D.OverlapBox(checkCenter, diveBreakFloorBoxSize, 0f, filter, breakFloorBuffer);
        for (int i = 0; i < count; i++)
        {
            Collider2D col = breakFloorBuffer[i];
            if (col == null) continue;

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
        playerAudio?.PlayFireballCast();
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
