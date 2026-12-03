using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Handles Hollow Knight-style enemy death: disables contact damage, launches corpse away from the lethal hit,
/// spawns optional death VFX, and settles the corpse cleanly onto solid ground.
/// </summary>
public class Enemy_DeadState : EnemyState
{
    private float settleTimer;
    private bool corpseSettled;

    /// <summary>
    /// Initializes the enemy death state.
    /// </summary>
    /// <param name="enemy">Owning <see cref="Enemy"/> controller.</param>
    /// <param name="stateMachine">Parent FSM controller.</param>
    /// <param name="animBoolName">Animator boolean parameter toggled during death.</param>
    public Enemy_DeadState(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// Disables contact damage, launches the body, spawns optional VFX, and freezes state transitions.
    /// </summary>
    public override void Enter()
    {
        base.Enter();

        corpseSettled = false;
        settleTimer = enemy.CorpseSettleDelay;

        if (enemy.ContactDamage != null)
        {
            enemy.ContactDamage.enabled = false;
        }

        enemy.transform.rotation = Quaternion.identity;
        SpawnDeathVfx();
        LaunchCorpsePhysics();
        stateMachine.SwitchOffStateMachine();
    }

    /// <summary>
    /// Settles the corpse rigidbody once it lands on ground or after the settle timeout expires.
    /// </summary>
    public override void Update()
    {
        if (corpseSettled || !enemy.KeepCorpse) return;

        settleTimer -= Time.deltaTime;
        bool landed = enemy.groundDetected && rb != null && rb.linearVelocity.y <= 0.1f;

        if (landed || settleTimer <= 0f)
        {
            SettleCorpse();
        }
    }

    private void SpawnDeathVfx()
    {
        GameObject vfxPrefab = enemy.DeathVfxPrefab;
        if (vfxPrefab == null) return;

        if (PoolManager.HasInstance)
        {
            PoolManager.Instance.Spawn(vfxPrefab, enemy.transform.position, Quaternion.identity);
        }
        else
        {
            Object.Instantiate(vfxPrefab, enemy.transform.position, Quaternion.identity);
        }
    }

    private void LaunchCorpsePhysics()
    {
        if (rb == null) return;

        if (!enemy.KeepCorpse)
        {
            if (enemy.BodyCollider != null) enemy.BodyCollider.enabled = false;
            rb.simulated = false;
            Object.Destroy(enemy.gameObject, enemy.CorpseLifetime > 0f ? enemy.CorpseLifetime : 0.5f);
            return;
        }

        float knockSign = ResolveLaunchDirection();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.simulated = true;
        rb.gravityScale = enemy.DeathGravityScale;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.linearVelocity = new Vector2(knockSign * enemy.DeathLaunchVelocity.x, enemy.DeathLaunchVelocity.y);
    }

    private void SettleCorpse()
    {
        corpseSettled = true;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        if (enemy.CorpseLifetime > 0f)
        {
            Object.Destroy(enemy.gameObject, enemy.CorpseLifetime);
        }
    }

    private float ResolveLaunchDirection()
    {
        if (enemy.LastDamageDealer == null) return -enemy.facingDir;
        return enemy.transform.position.x >= enemy.LastDamageDealer.position.x ? 1f : -1f;
    }
}
