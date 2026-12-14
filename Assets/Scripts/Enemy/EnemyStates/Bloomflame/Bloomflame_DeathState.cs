using UnityEngine;

/// <summary>
/// Mirrors export_alt Flamebearer death sequence:
/// Death Start (1.5s screaming loop + sprite jitter + crimson embers + death/absorb cue)
/// -> Grimm Flash + scarlet explosion burst + camera shake -> Destroy.
/// </summary>
public class Bloomflame_DeathState : Enemy_DeadState
{
    private readonly Enemy_BloomflameBase flame;
    private float explodeTimer;
    private Vector3 baseSpriteLocalPos;
    private bool exploded;

    protected override bool DeferDeathVfxOnEnter => true;

    public Bloomflame_DeathState(Enemy_BloomflameBase flame, StateMachine stateMachine, string animBoolName)
        : base(flame, stateMachine, animBoolName)
    {
        this.flame = flame;
    }

    public override void Enter()
    {
        base.Enter();
        exploded = false;
        explodeTimer = Mathf.Max(0.1f, flame.DeathScreamDuration);
        if (flame.SpriteRenderer != null)
        {
            baseSpriteLocalPos = flame.SpriteRenderer.transform.localPosition;
        }
        flame.SetDeathEmbersActive(true);
    }

    public override void Exit()
    {
        if (flame.SpriteRenderer != null)
        {
            flame.SpriteRenderer.transform.localPosition = baseSpriteLocalPos;
        }
        flame.SetDeathEmbersActive(false);
        base.Exit();
    }

    public override void Update()
    {
        if (exploded) return;

        if (flame.SpriteRenderer != null)
        {
            Vector2 jitter = Random.insideUnitCircle * 0.12f;
            flame.SpriteRenderer.transform.localPosition = baseSpriteLocalPos + new Vector3(jitter.x, jitter.y, 0f);
        }

        explodeTimer -= Time.deltaTime;
        if (explodeTimer <= 0f)
        {
            exploded = true;
            if (flame.SpriteRenderer != null)
            {
                flame.SpriteRenderer.transform.localPosition = baseSpriteLocalPos;
            }
            flame.SetDeathEmbersActive(false);
            SpawnDeathVfx();
            Object.Destroy(flame.gameObject);
        }
    }
}
