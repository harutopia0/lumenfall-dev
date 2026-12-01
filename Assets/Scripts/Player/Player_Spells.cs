using UnityEngine;
using Lumenfall.Core;

// Owns Player spell configuration, Soul consumption, and spell projectile/VFX triggers.
public class Player_Spells : MonoBehaviour
{
    public enum SpellCastType
    {
        Fireball,
        Scream,
        DesolateDive
    }

    private const int SpellSoulCost = 33;

    [Header("Spell Details")]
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

    public float DiveHopForce => diveHopForce;
    public float DiveHopDuration => diveHopDuration;
    public float DiveAnticDuration => diveAnticDuration;
    public float DiveFallSpeed => diveFallSpeed;
    public float DiveFallDamage => diveFallDamage;
    public Vector2 DiveFallHitboxOffset => diveFallHitboxOffset;
    public Vector2 DiveFallHitboxSize => diveFallHitboxSize;
    public LayerMask WhatIsEnemy => whatIsEnemy;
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

    // Validates and consumes Soul for casting, returning the resolved spell type for FSM transition.
    public bool TryConsumeSpell(Vector2 moveInput, out SpellCastType spellType)
    {
        spellType = SpellCastType.Fireball;
        if (soul != null && !soul.HasEnoughSoul(SpellSoulCost))
        {
            return false;
        }

        soul?.ConsumeSoul(SpellSoulCost);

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

    // Spawns the upward Scream burst VFX.
    public void TriggerScreamCast()
    {
        playerVfx.PlayScreamVfx();
    }

    // Spawns the Desolate Dive landing shockwave and returns its instance, or null if unassigned.
    public GameObject TriggerDiveShockwave()
    {
        return playerVfx.PlayDiveShockwaveVfx();
    }

    // Checks a box directly below the player and breaks matching breakable floor colliders.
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

    // Spawns the Fireball muzzle flash VFX.
    public void TriggerFireballCast()
    {
        playerVfx.PlayFireballMuzzleVfx();
    }

    // Spawns a pooled Fireball projectile and applies horizontal cast recoil to the Rigidbody2D.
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
