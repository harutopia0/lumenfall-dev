using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Mirrors export_alt Corpse Lobster death sequence:
/// Steam (1.8s grounded trembling + rising orange steam puffs + rumble)
/// -> Blow (spawn BriarBeast_DeathVfx + fling Lob_corpse_chunk &amp; Lob_skull + swap to collapsed Lob_corpse_base)
/// -> Ready (collapsed shell remains on floor with gentle lingering steam).
/// </summary>
public class Beast_DeathState : Enemy_DeadState
{
    private const float SteamDuration = 1.8f;
    private const float ReadySteamDecayDuration = 2.5f;

    private readonly Boss_BriarBeast beast;
    private int phase; // 0 = Steam, 1 = Ready decay, 2 = Done
    private float timer;
    private float readyTimer;
    private float elapsed;
    private float shakeTimer;
    private Vector3 baseSpriteLocalPos;

    protected override bool DeferDeathVfxOnEnter => true;

    public Beast_DeathState(Boss_BriarBeast beast, StateMachine stateMachine, string animBoolName)
        : base(beast, stateMachine, animBoolName)
    {
        this.beast = beast;
    }

    public override void Enter()
    {
        phase = 0;
        timer = SteamDuration;
        readyTimer = 0f;
        elapsed = 0f;
        shakeTimer = 0f;

        beast.SetRollEffectActive(false);
        beast.DeactivateSpitAnticHitbox();
        beast.DeactivateSpitHitbox();
        beast.DeactivateHitBallHitbox();

        if (beast.ContactDamage != null) beast.ContactDamage.enabled = false;
        beast.transform.rotation = Quaternion.identity;
        if (rb != null)
        {
            rb.rotation = 0f;
            rb.linearVelocity = new Vector2(0f, Mathf.Min(0f, rb.linearVelocity.y));
        }

        beast.SetExclusiveAnimBool(beast.HasAnimParam("roar") ? "roar" : "idle");
        beast.EnemyAudio?.PlayDeath();
        stateMachine.SwitchOffStateMachine();

        if (beast.SpriteRenderer != null)
        {
            baseSpriteLocalPos = beast.SpriteRenderer.transform.localPosition;
        }
        beast.SetCorpseSteamActive(true, highRate: true);
        beast.SetSteamBloodActive(true);
    }

    public override void Exit()
    {
        if (beast.SpriteRenderer != null)
        {
            beast.SpriteRenderer.transform.localPosition = baseSpriteLocalPos;
        }
        beast.SetSteamBloodActive(false);
        beast.SetCorpseSteamActive(false, highRate: false);
        base.Exit();
    }

    public override void Update()
    {
        if (phase == 1)
        {
            readyTimer -= Time.deltaTime;
            float remaining = Mathf.Clamp01(readyTimer / ReadySteamDecayDuration);
            beast.SetCorpseSteamEmissionRate(14f * remaining);
            if (readyTimer <= 0f)
            {
                phase = 2;
                beast.SetCorpseSteamEmissionRate(0f);
                beast.SetCorpseSteamActive(false, highRate: false);
            }
            return;
        }

        if (phase != 0) return;

        if (beast.SpriteRenderer != null)
        {
            Vector2 jitter = Random.insideUnitCircle * 0.14f;
            beast.SpriteRenderer.transform.localPosition = baseSpriteLocalPos + new Vector3(jitter.x, jitter.y, 0f);
        }

        elapsed += Time.deltaTime;
        beast.SetCorpseSteamProgress(Mathf.Clamp01(elapsed / SteamDuration));

        shakeTimer -= Time.deltaTime;
        if (shakeTimer <= 0f)
        {
            shakeTimer = 0.25f;
            EventBus.Publish(new CameraShakeEvent(0.15f));
        }

        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            phase = 1;
            readyTimer = ReadySteamDecayDuration;
            if (beast.SpriteRenderer != null)
            {
                beast.SpriteRenderer.transform.localPosition = baseSpriteLocalPos;
            }
            beast.SetSteamBloodActive(false);
            beast.SetExclusiveAnimBool("dead");
            SpawnDeathVfx();
            beast.SpawnCorpseChunks();
            beast.SetCorpseSteamEmissionRate(14f);

            if (beast.BodyCollider != null) beast.BodyCollider.enabled = false;
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.bodyType = RigidbodyType2D.Kinematic;
            }
        }
    }

    public override void PhysicsUpdate()
    {
        // Keep grounded without Enemy_DeadState corpse launch
    }
}
