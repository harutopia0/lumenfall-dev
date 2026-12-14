using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Mirrors export_alt Ghost Death Hu sequence:
/// Pause (0.45s sprite jitter + Elder_Hu_death) -> Blow (0.95s jitter + white-gold Dream Ghost particles + camera shake)
/// -> End (spawn Ringfall_DeathVfx white-gold flash/burst + Destroy).
/// </summary>
public class RingfallElder_DeathState : Enemy_DeadState
{
    private const float PauseDuration = 0.45f;
    private const float BlowDuration = 0.95f;

    private readonly Boss_RingfallElder elder;
    private int phase; // 0 = Pause, 1 = Blow, 2 = End
    private float timer;
    private Vector3 baseSpriteLocalPos;

    protected override bool DeferDeathVfxOnEnter => true;

    public RingfallElder_DeathState(Boss_RingfallElder elder, StateMachine stateMachine, string animBoolName)
        : base(elder, stateMachine, animBoolName)
    {
        this.elder = elder;
    }

    public override void Enter()
    {
        base.Enter();
        phase = 0;
        timer = PauseDuration;
        if (elder.SpriteRenderer != null)
        {
            baseSpriteLocalPos = elder.SpriteRenderer.transform.localPosition;
        }
    }

    public override void Exit()
    {
        if (elder.SpriteRenderer != null)
        {
            elder.SpriteRenderer.transform.localPosition = baseSpriteLocalPos;
        }
        elder.SetDeathBlowParticlesActive(false);
        base.Exit();
    }

    public override void Update()
    {
        if (phase >= 2) return;

        if (elder.SpriteRenderer != null)
        {
            Vector2 jitter = Random.insideUnitCircle * 0.12f;
            elder.SpriteRenderer.transform.localPosition = baseSpriteLocalPos + new Vector3(jitter.x, jitter.y, 0f);
        }

        timer -= Time.deltaTime;
        if (timer > 0f) return;

        if (phase == 0)
        {
            phase = 1;
            timer = BlowDuration;
            elder.SetDeathBlowParticlesActive(true);
            EventBus.Publish(new CameraShakeEvent(0.20f));
        }
        else if (phase == 1)
        {
            phase = 2;
            if (elder.SpriteRenderer != null)
            {
                elder.SpriteRenderer.transform.localPosition = baseSpriteLocalPos;
            }
            elder.SetDeathBlowParticlesActive(false);
            SpawnDeathVfx();
            Object.Destroy(elder.gameObject);
        }
    }
}
