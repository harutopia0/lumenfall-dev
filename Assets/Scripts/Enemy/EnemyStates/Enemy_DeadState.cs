using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Handles enemy death: disables contact damage, launches corpse away from the lethal hit,
/// spawns optional death VFX, and settles the corpse cleanly onto solid ground.
/// </summary>
public class Enemy_DeadState : EnemyState
{
    private const float MinLaunchAirTime = 0.05f;

    private float airTime;
    private float settleTimer;
    private bool corpseSettled;
    private string activeDeathParam;

    protected virtual bool DeferDeathVfxOnEnter => false;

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

        string deathParam = enemy.HasAnimParam("deathAir") ? "deathAir" : animBoolName;
        activeDeathParam = deathParam;
        enemy.SetExclusiveAnimBool(deathParam);

        corpseSettled = false;
        airTime = 0f;
        settleTimer = enemy.CorpseSettleDelay;

        if (enemy.ContactDamage != null)
        {
            enemy.ContactDamage.enabled = false;
        }

        enemy.transform.rotation = Quaternion.identity;
        if (rb != null) rb.rotation = 0f;

        enemy.ApplyCorpseColliderOverride();
        if (!DeferDeathVfxOnEnter)
        {
            SpawnDeathVfx();
        }
        enemy.EnemyAudio?.PlayDeath();
        LaunchCorpsePhysics();
        Physics2D.SyncTransforms();
        stateMachine.SwitchOffStateMachine();
    }

    public override void Exit()
    {
        enemy.ClearAllAnimBools();
        base.Exit();
    }

    /// <summary>
    /// Destroys non-persistent corpses immediately after their death clip emits <c>CurrentStateTrigger</c>.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (!enemy.KeepCorpse)
        {
            settleTimer -= Time.deltaTime;
            bool clipFinished = false;
            Animator animator = enemy.anim;
            if (animator != null && !animator.IsInTransition(0))
            {
                AnimatorStateInfo st = animator.GetCurrentAnimatorStateInfo(0);
                bool inDeathState = (!string.IsNullOrEmpty(activeDeathParam) && st.IsName(activeDeathParam))
                    || st.IsName("dead")
                    || st.IsName("death");
                if (inDeathState && !st.loop && st.normalizedTime >= 1.0f)
                {
                    clipFinished = true;
                }
            }
            if (triggerCalled || clipFinished || settleTimer <= 0f)
            {
                Object.Destroy(enemy.gameObject);
            }
        }
    }

    /// <summary>
    /// Settles the corpse rigidbody once its collider makes real upward floor contact or after timeout.
    /// </summary>
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (corpseSettled || !enemy.KeepCorpse) return;

        airTime += Time.fixedDeltaTime;
        settleTimer -= Time.fixedDeltaTime;

        bool landed = airTime >= MinLaunchAirTime
            && enemy.HasGroundFloorContact()
            && rb != null
            && rb.linearVelocity.y <= 0.1f;

        if (landed || settleTimer <= 0f)
        {
            SettleCorpse();
        }
    }

    protected virtual void SpawnDeathVfx()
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
        if (!enemy.KeepCorpse)
        {
            if (enemy.BodyCollider != null) enemy.BodyCollider.enabled = false;
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.simulated = false;
            }
            return;
        }

        if (rb == null) return;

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
        if (enemy.HasAnimParam("deathLand"))
        {
            enemy.SetExclusiveAnimBool("deathLand");
        }

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }
    }

    private float ResolveLaunchDirection()
    {
        if (enemy.LastDamageDealer == null) return -enemy.facingDir;
        return enemy.transform.position.x >= enemy.LastDamageDealer.position.x ? 1f : -1f;
    }
}
