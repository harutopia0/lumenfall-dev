using UnityEngine;

/// <summary>
/// Post-attack teleport reposition state for <see cref="Enemy_BloomflameBase"/>
/// (export_alt <c>Tele Out (0.30s) -> Attack Pause (0.85..1.25s hidden) -> Tele In (0.40s, >= 1.0u clear) -> Follow</c>).
/// </summary>
public class Bloomflame_TeleportState : EnemyState
{
    private readonly Enemy_BloomflameBase flame;
    private int phase; // 0 = teleOut (visible), 1 = hidden pause, 2 = teleIn
    private float timer;

    public Bloomflame_TeleportState(Enemy_BloomflameBase flame, StateMachine stateMachine, string animBoolName)
        : base(flame, stateMachine, animBoolName)
    {
        this.flame = flame;
    }

    public override void Enter()
    {
        base.Enter();
        phase = 0;
        timer = flame.TeleportOutDuration;
        flame.SetInvulnerable(true);
        flame.SetBodyVisible(true);
        flame.SetExclusiveAnimBool("teleOut");
        flame.SpawnTeleVfx();
        flame.PlayTeleportOutSfx();
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }

    public override void Exit()
    {
        base.Exit();
        flame.SetInvulnerable(false);
        flame.SetBodyVisible(true);
        flame.SetAnimBoolSafe("teleOut", false);
        flame.SetAnimBoolSafe("teleIn", false);
    }

    public override void Update()
    {
        base.Update();
        timer -= Time.deltaTime;

        if (phase == 0 && timer <= 0f)
        {
            phase = 1;
            timer = Random.Range(0.85f, 1.25f);
            flame.SetBodyVisible(false);
            flame.SetInvulnerable(true);
            flame.EnemyAudio?.SetMovementLoop(false);
        }
        else if (phase == 1 && timer <= 0f)
        {
            RepositionNearPlayer();
            phase = 2;
            timer = flame.TeleportInDuration;
            flame.SetBodyVisible(true);
            flame.SetInvulnerable(false);
            flame.SetExclusiveAnimBool("teleIn");
            flame.SpawnTeleVfx();
            flame.EnemyAudio?.SetMovementLoop(true);
            if (flame.Target != null) flame.ForceFaceTarget(flame.Target.position);
        }
        else if (phase == 2 && timer <= 0f)
        {
            flame.OnTeleportComplete();
        }
    }

    private void RepositionNearPlayer()
    {
        if (flame.Target == null) return;
        Vector3 p = flame.Target.position;
        flame.ProbeRoomHorizontalWalls(new Vector2(p.x, p.y + 1.0f), 45f, 1.2f, out float minX, out float maxX);
        float side = Random.value < 0.5f ? -1f : 1f;
        float offsetX = Random.Range(6.0f, 11.0f);
        float offsetY = Random.Range(2.0f, 5.5f);
        float candX = p.x + side * offsetX;
        if (candX < minX || candX > maxX)
        {
            candX = p.x - side * offsetX;
        }
        Vector2 clamped = flame.ClampHoverPosition(new Vector2(candX, p.y + offsetY));
        flame.transform.position = new Vector3(clamped.x, clamped.y, flame.transform.position.z);
        if (rb != null) rb.position = flame.transform.position;
        Physics2D.SyncTransforms();
    }
}
