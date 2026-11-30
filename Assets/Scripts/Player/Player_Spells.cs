using UnityEngine;
using Lumenfall.Core;

public class Player_Spells : MonoBehaviour
{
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

    private Player player;
    private Player_Soul soul;
    private Player_VFX playerVfx;
    private Rigidbody2D rb;

    private void Awake()
    {
        player = GetComponent<Player>();
        soul = GetComponent<Player_Soul>();
        playerVfx = GetComponent<Player_VFX>();
        rb = GetComponent<Rigidbody2D>();
    }

    public bool TryCastSpell()
    {
        if (player == null) return false;
        if (soul != null && !soul.HasEnoughSoul(SpellSoulCost))
        {
            return false;
        }

        soul?.ConsumeSoul(SpellSoulCost);

        if (player.moveInput.y > 0.5f)
        {
            player.ChangeState(player.screamState);
        }
        else if (player.moveInput.y < -0.5f)
        {
            player.ChangeState(player.diveAnticState);
        }
        else
        {
            player.ChangeState(player.fireballState);
        }

        return true;
    }

    public void TriggerScreamCast()
    {
        playerVfx?.PlayScreamVfx();
    }

    public GameObject TriggerDiveShockwave()
    {
        return playerVfx?.PlayDiveShockwaveVfx();
    }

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

    public void TriggerFireballCast()
    {
        playerVfx?.PlayFireballMuzzleVfx();
    }

    public void SpawnFireballProjectile()
    {
        if (fireballPrefab == null || player == null) return;

        Vector3 spawnPos = transform.position + new Vector3(fireballOffset.x * player.facingDir, fireballOffset.y, fireballOffset.z);
        GameObject fireball = PoolManager.HasInstance
            ? PoolManager.Instance.Spawn(fireballPrefab, spawnPos, Quaternion.identity)
            : Instantiate(fireballPrefab, spawnPos, Quaternion.identity);

        Fireball_Projectile proj = fireball.GetComponent<Fireball_Projectile>();
        proj?.Initialize(player.facingDir);

        if (rb != null)
        {
            float recoilSpeed = player.groundDetected ? 4f : 5.5f;
            rb.linearVelocity = new Vector2(-player.facingDir * recoilSpeed, 0f);
        }
    }

    private void OnDrawGizmosSelected()
    {
        int dir = player != null && player.facingDir != 0 ? player.facingDir : 1;
        Gizmos.color = Color.cyan;
        Vector3 fbPos = transform.position + new Vector3(fireballOffset.x * dir, fireballOffset.y, fireballOffset.z);
        Gizmos.DrawWireSphere(fbPos, 0.15f);

        Gizmos.color = Color.magenta;
        Gizmos.DrawWireCube((Vector2)transform.position + diveFallHitboxOffset, diveFallHitboxSize);
    }
}
