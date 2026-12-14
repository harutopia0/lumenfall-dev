using UnityEngine;

/// <summary>
/// High-speed aimed dash attack for <see cref="Enemy_BloomflameBase"/>
/// (export_alt <c>Dash Antic (12 u/s backward recoil, 0.50s) -> Dash (40/50/60 u/s, FaceAngle, stops >= 1.0u from terrain) -> Dash End -> Tele Out</c>).
/// </summary>
public class Bloomflame_DashState : EnemyState
{
    private const float DashEndClipDuration = 0.25f;

    private readonly Enemy_BloomflameBase flame;
    private int phase; // 0 = antic recoil, 1 = dash, 2 = end
    private float timer;
    private float recoilSpeed;
    private Vector2 dashDir;
    private bool returnedToIdle;

    public Bloomflame_DashState(Enemy_BloomflameBase flame, StateMachine stateMachine, string animBoolName)
        : base(flame, stateMachine, animBoolName)
    {
        this.flame = flame;
    }

    public override void Enter()
    {
        base.Enter();
        phase = 0;
        returnedToIdle = false;
        timer = flame.DashAnticDuration;
        recoilSpeed = 12f;
        if (flame.Target != null)
        {
            flame.ForceFaceTarget(flame.Target.position);
            dashDir = ((Vector2)flame.Target.position - (Vector2)flame.transform.position).normalized;
        }
        else
        {
            dashDir = new Vector2(flame.facingDir, 0f);
        }

        flame.SetExclusiveAnimBool("dashAntic");
        flame.PlayDashPrepareSfx();
    }

    public override void Exit()
    {
        base.Exit();
        ResetSpriteRotation();
        flame.ClearAllAnimBools();
    }

    public override void Update()
    {
        base.Update();
        timer -= Time.deltaTime;

        if (phase == 0 && timer <= 0f)
        {
            phase = 1;
            timer = flame.DashDuration;
            if (flame.Target != null)
            {
                flame.ForceFaceTarget(flame.Target.position);
                dashDir = ((Vector2)flame.Target.position - (Vector2)flame.transform.position).normalized;
            }
            ApplyDashTilt();
            flame.SetExclusiveAnimBool("dash");
            flame.PlayDashSfx();
        }
        else if (phase == 1 && timer <= 0f)
        {
            EnterDashEnd();
        }
        else if (phase == 2 && !returnedToIdle && timer <= flame.DashEndDuration - DashEndClipDuration)
        {
            returnedToIdle = true;
            flame.SetExclusiveAnimBool("idle");
        }

        if (phase == 2 && timer <= 0f)
        {
            stateMachine.ChangeState(flame.TeleportState);
        }
    }

    private void EnterDashEnd()
    {
        if (phase == 2) return;
        phase = 2;
        returnedToIdle = false;
        timer = flame.DashEndDuration;
        ResetSpriteRotation();
        if (rb != null) rb.linearVelocity = Vector2.zero;
        flame.SetExclusiveAnimBool(flame.HasAnimParam("dashEnd") ? "dashEnd" : "idle");
    }

    private void ApplyDashTilt()
    {
        if (flame.SpriteRenderer == null) return;
        float angle = Mathf.Atan2(dashDir.y, dashDir.x * flame.facingDir) * Mathf.Rad2Deg;
        flame.SpriteRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void ResetSpriteRotation()
    {
        if (flame.SpriteRenderer != null)
        {
            flame.SpriteRenderer.transform.localRotation = Quaternion.identity;
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (phase == 0)
        {
            Vector2 backDir = -dashDir;
            LayerMask terrainMask = flame.TerrainLayerMask;
            if (terrainMask != 0 && flame.BodyCollider != null)
            {
                Bounds b = flame.BodyCollider.bounds;
                if (Physics2D.BoxCast(b.center, b.size, 0f, backDir, Enemy.FlyingTerrainClearance, terrainMask).collider != null)
                {
                    recoilSpeed = 0f;
                }
            }
            recoilSpeed *= Mathf.Pow(0.9f, Time.fixedDeltaTime * 50f);
            Vector2 v = backDir * recoilSpeed;
            flame.SetMovementVelocity(v.x, v.y, allowFlip: false);
        }
        else if (phase == 1)
        {
            LayerMask terrainMask = flame.TerrainLayerMask;
            if (terrainMask != 0 && flame.BodyCollider != null)
            {
                Bounds b = flame.BodyCollider.bounds;
                float stepDist = flame.DashSpeed * Time.fixedDeltaTime + Enemy.FlyingTerrainClearance;
                RaycastHit2D hit = Physics2D.BoxCast(b.center, b.size, 0f, dashDir, stepDist, terrainMask);
                if (hit.collider != null)
                {
                    float safeTravel = Mathf.Max(0f, hit.distance - Enemy.FlyingTerrainClearance);
                    if (safeTravel > 0.001f)
                    {
                        Vector2 clampedPos = (Vector2)flame.transform.position + dashDir * safeTravel;
                        flame.transform.position = new Vector3(clampedPos.x, clampedPos.y, flame.transform.position.z);
                        if (rb != null) rb.position = clampedPos;
                    }
                    EnterDashEnd();
                    return;
                }
            }

            Vector2 v = dashDir * flame.DashSpeed;
            flame.SetMovementVelocity(v.x, v.y, allowFlip: false);
        }
        else if (phase == 2 && rb != null)
        {
            Vector2 slowed = Vector2.MoveTowards(rb.linearVelocity, Vector2.zero, 60f * Time.fixedDeltaTime);
            flame.SetMovementVelocity(slowed.x, slowed.y, allowFlip: false);
        }
    }
}
