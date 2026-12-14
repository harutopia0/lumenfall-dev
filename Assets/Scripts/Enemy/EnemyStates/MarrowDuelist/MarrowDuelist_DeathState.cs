using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Mirrors export_alt <c>CorpseDeathStun</c> for <see cref="Enemy_MarrowDuelist"/> (Corpse Mage Knight):
/// DeathStun (0.75s frozen kinematic + horizontal jitter +/-0.15 + orange flashInfectedLoop + Corpse Steam)
/// -> 2x DeathWaveInfected burst + camera shake -> launch corpse (<c>Death_Air -> Death_Land</c>) and settle.
/// </summary>
public class MarrowDuelist_DeathState : Enemy_DeadState
{
    private const float StunDuration = 0.75f;
    private const float JitterRange = 0.15f;
    private const float MinLaunchAirTime = 0.05f;

    private readonly Enemy_MarrowDuelist boss;
    private int phase; // 0 = DeathStun, 1 = AirLaunch, 2 = Settled
    private float timer;
    private float airTime;
    private float settleTimer;
    private Vector3 baseSpriteLocalPos;
    private Color baseSpriteColor = Color.white;

    protected override bool DeferDeathVfxOnEnter => true;

    public MarrowDuelist_DeathState(Enemy_MarrowDuelist boss, StateMachine stateMachine, string animBoolName)
        : base(boss, stateMachine, animBoolName)
    {
        this.boss = boss;
    }

    public override void Enter()
    {
        phase = 0;
        timer = StunDuration;
        airTime = 0f;
        settleTimer = Mathf.Max(4.0f, boss.CorpseSettleDelay);

        if (boss.ContactDamage != null) boss.ContactDamage.enabled = false;
        boss.DeactivateMeleeHitbox();
        boss.DeactivateStompHitbox();
        boss.SetBodyVisible(true);
        boss.SetInvulnerable(true);

        boss.transform.rotation = Quaternion.identity;
        if (rb != null)
        {
            rb.rotation = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.linearVelocity = Vector2.zero;
        }

        string deathParam = boss.HasAnimParam("deathAir") ? "deathAir" : animBoolName;
        boss.SetExclusiveAnimBool(deathParam);
        boss.EnemyAudio?.PlayDeath();
        stateMachine.SwitchOffStateMachine();

        if (boss.SpriteRenderer != null)
        {
            baseSpriteLocalPos = boss.SpriteRenderer.transform.localPosition;
            baseSpriteColor = boss.SpriteRenderer.color;
        }
        boss.SetCorpseSteamActive(true);
    }

    public override void Exit()
    {
        if (boss.SpriteRenderer != null)
        {
            boss.SpriteRenderer.transform.localPosition = baseSpriteLocalPos;
            boss.SpriteRenderer.color = baseSpriteColor;
        }
        boss.SetCorpseSteamActive(false);
        base.Exit();
    }

    public override void Update()
    {
        if (phase != 0) return;

        if (boss.SpriteRenderer != null)
        {
            float jx = Random.Range(-JitterRange, JitterRange);
            boss.SpriteRenderer.transform.localPosition = baseSpriteLocalPos + new Vector3(jx, 0f, 0f);
            float pulse = Mathf.PingPong(Time.time * 14f, 1f);
            boss.SpriteRenderer.color = Color.Lerp(baseSpriteColor, new Color(1f, 0.55f, 0.1f, 1f), pulse);
        }

        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            if (boss.SpriteRenderer != null)
            {
                boss.SpriteRenderer.transform.localPosition = baseSpriteLocalPos;
                boss.SpriteRenderer.color = baseSpriteColor;
            }

            SpawnScaledDeathVfx();
            EventBus.Publish(new CameraShakeEvent(0.45f));

            phase = 1;
            boss.ApplyCorpseColliderOverride();
            if (rb != null)
            {
                float knockSign = boss.LastDamageDealer != null
                    ? (boss.transform.position.x >= boss.LastDamageDealer.position.x ? 1f : -1f)
                    : -boss.facingDir;
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.simulated = true;
                rb.gravityScale = boss.DeathGravityScale;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                rb.linearVelocity = new Vector2(knockSign * boss.DeathLaunchVelocity.x, boss.DeathLaunchVelocity.y);
            }
            Physics2D.SyncTransforms();
        }
    }

    public override void PhysicsUpdate()
    {
        if (phase != 1) return;

        airTime += Time.fixedDeltaTime;
        settleTimer -= Time.fixedDeltaTime;

        bool landed = airTime >= MinLaunchAirTime
            && boss.HasGroundFloorContact()
            && rb != null
            && rb.linearVelocity.y <= 0.1f;

        if (landed || settleTimer <= 0f)
        {
            phase = 2;
            if (boss.HasAnimParam("deathLand"))
            {
                boss.SetExclusiveAnimBool("deathLand");
            }

            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.bodyType = RigidbodyType2D.Kinematic;
            }
            boss.SetCorpseSteamActive(false);
        }
    }

    private void SpawnScaledDeathVfx()
    {
        GameObject vfxPrefab = boss.DeathVfxPrefab;
        if (vfxPrefab == null) return;

        GameObject instance = PoolManager.HasInstance
            ? PoolManager.Instance.Spawn(vfxPrefab, boss.transform.position, Quaternion.identity)
            : Object.Instantiate(vfxPrefab, boss.transform.position, Quaternion.identity);

        if (instance != null && instance.TryGetComponent(out EnemyDeathVFX deathVfx))
        {
            deathVfx.SetScaleMultiplier(2f);
        }
    }
}
