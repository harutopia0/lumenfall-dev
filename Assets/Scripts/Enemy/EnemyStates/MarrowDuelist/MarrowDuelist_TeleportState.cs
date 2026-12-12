using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Teleport &amp; Up-Tele-Stomp state for <see cref="Enemy_MarrowDuelist"/> (Mage Knight).
/// Supports TeleportAntic -> TeleOut -> SideTele (chains into DashSlash or CastOrb) and UpTeleStomp (plunge from above).
/// </summary>
public class MarrowDuelist_TeleportState : EnemyState
{
    private readonly Enemy_MarrowDuelist boss;
    private bool isUpStomp;
    private int phase; // 0 = teleportAntic, 1 = teleOut, 2 = teleIn, 3 = stompAntic, 4 = stompAir, 5 = stompLand
    private float timer;
    private float savedGravity;

    public MarrowDuelist_TeleportState(Enemy_MarrowDuelist boss, StateMachine stateMachine, string animBoolName)
        : base(boss, stateMachine, animBoolName)
    {
        this.boss = boss;
    }

    public void Configure(bool upStomp) => isUpStomp = upStomp;

    public override void Enter()
    {
        base.Enter();
        phase = 0;
        timer = boss.TeleportAnticDuration;
        savedGravity = rb != null ? rb.gravityScale : 1f * Enemy.ExportAltGravityScale;
        boss.SetExclusiveAnimBool(boss.HasAnimParam("teleAntic") ? "teleAntic" : "teleportAntic");
    }

    public override void Exit()
    {
        base.Exit();
        boss.SetInvulnerable(false);
        boss.SetBodyVisible(true);
        if (rb != null) rb.gravityScale = savedGravity;
        boss.DeactivateMeleeHitbox();
        boss.DeactivateStompHitbox();
        boss.ClearAllAnimBools();
    }

    public override void Update()
    {
        base.Update();
        timer -= Time.deltaTime;

        if (phase == 0 && timer <= 0f)
        {
            phase = 1;
            timer = boss.TeleportOutDuration;
            boss.SetInvulnerable(true);
            boss.SetBodyVisible(false);
            boss.SetExclusiveAnimBool("teleOut");
            boss.SpawnTeleVfx();
            boss.PlayTeleportSfx();
        }
        else if (phase == 1 && timer <= 0f)
        {
            RepositionForTeleport();

            if (isUpStomp)
            {
                phase = 3;
                timer = boss.StompAnticDuration;
                if (rb != null) rb.gravityScale = 0f;
                boss.SetBodyVisible(true);
                boss.SetInvulnerable(false);
                boss.SetExclusiveAnimBool("stompAntic");
                boss.SpawnTeleVfx();
            }
            else
            {
                phase = 2;
                timer = boss.TeleportInDuration;
                boss.SetBodyVisible(true);
                boss.SetInvulnerable(false);
                boss.SetExclusiveAnimBool("teleIn");
                boss.SpawnTeleVfx();
                if (boss.Target != null) boss.ForceFaceTarget(boss.Target.position);
            }
        }
        else if (phase == 2 && timer <= 0f)
        {
            if (Random.value < 0.5f)
                stateMachine.ChangeState(boss.DashSlashState);
            else
                stateMachine.ChangeState(boss.CastOrbState);
        }
        else if (phase == 3 && timer <= 0f)
        {
            phase = 4;
            timer = 1.5f; // max air plunge safety
            boss.SetExclusiveAnimBool("stompAir");
            boss.ActivateStompHitbox();
            boss.PlayDownslashSfx();
        }
        else if (phase == 4 && (boss.HasGroundFloorContact() || timer <= 0f))
        {
            phase = 5;
            timer = boss.StompLandDuration;
            if (rb != null) rb.gravityScale = savedGravity;
            boss.SetExclusiveAnimBool("stompLand");
            EventBus.Publish(new CameraShakeEvent(0.35f));
        }
        else if (phase == 5 && timer <= 0f)
        {
            boss.DeactivateStompHitbox();
            stateMachine.ChangeState(boss.IdleMoveState);
        }
        if (phase == 5 && timer <= boss.StompLandDuration * 0.5f)
        {
            boss.DeactivateStompHitbox();
        }
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (phase == 0 || phase == 1 || phase == 3 || phase == 5)
        {
            boss.SetMovementVelocity(0f, 0f, allowFlip: false);
        }
        else if (phase == 4)
        {
            boss.SetMovementVelocity(0f, -boss.StompPlungeSpeed, allowFlip: false);
        }
    }

    private void RepositionForTeleport()
    {
        if (boss.Target == null) return;
        Vector3 p = boss.Target.position;
        boss.ProbeRoomHorizontalWalls(new Vector2(p.x, p.y + 1.0f), 45f, 1.3f, out float roomMinX, out float roomMaxX);
        if (boss.UseArenaBounds && boss.ArenaBounds.IsResolved)
        {
            roomMinX = Mathf.Max(roomMinX, boss.ArenaBounds.MinX);
            roomMaxX = Mathf.Min(roomMaxX, boss.ArenaBounds.MaxX);
        }

        if (!isUpStomp)
        {
            float side = Random.value < 0.5f ? -1f : 1f;
            float offset = boss.SideTeleOffset + Random.Range(-1f, 1f);
            float candA = p.x + side * offset;
            float candB = p.x - side * offset;

            float? chosenX = null;
            float chosenFloorY = 0f;

            if (TryValidateSideTeleX(candA, p.y, roomMinX, roomMaxX, minSepFromSelf: 2.0f, out float floorA))
            {
                chosenX = candA;
                chosenFloorY = floorA;
            }
            else if (TryValidateSideTeleX(candB, p.y, roomMinX, roomMaxX, minSepFromSelf: 2.0f, out float floorB))
            {
                chosenX = candB;
                chosenFloorY = floorB;
            }
            else
            {
                bool okA = TryValidateSideTeleX(candA, p.y, roomMinX, roomMaxX, minSepFromSelf: 0f, out floorA);
                bool okB = TryValidateSideTeleX(candB, p.y, roomMinX, roomMaxX, minSepFromSelf: 0f, out floorB);
                if (okA && (!okB || Mathf.Abs(candA - boss.transform.position.x) >= Mathf.Abs(candB - boss.transform.position.x)))
                {
                    chosenX = candA;
                    chosenFloorY = floorA;
                }
                else if (okB)
                {
                    chosenX = candB;
                    chosenFloorY = floorB;
                }
            }

            if (chosenX.HasValue)
            {
                boss.transform.position = new Vector3(chosenX.Value, chosenFloorY, boss.transform.position.z);
                if (rb != null) rb.position = boss.transform.position;
                Physics2D.SyncTransforms();
                return;
            }

            // export_alt Side Tele Aim :: CANCEL -> Up Tele Aim when both horizontal offsets are blocked
            isUpStomp = true;
        }

        float stompX = Mathf.Clamp(p.x, roomMinX, roomMaxX);
        float desiredY = p.y + boss.UpStompHeight;
        LayerMask terrainMask = boss.TerrainLayerMask;
        if (terrainMask != 0)
        {
            RaycastHit2D ceilHit = Physics2D.Raycast(new Vector2(stompX, p.y + 1.0f), Vector2.up, boss.UpStompHeight + 3.0f, terrainMask);
            if (ceilHit.collider != null)
            {
                desiredY = Mathf.Min(desiredY, ceilHit.point.y - 1.5f);
            }
        }
        Vector2 clamped = boss.ClampFlyingPosition(
            new Vector2(stompX, desiredY),
            boss.UseArenaBounds ? boss.ArenaBounds : default(EnemyArenaBounds),
            Enemy.FlyingTerrainClearance);
        boss.transform.position = new Vector3(clamped.x, clamped.y, boss.transform.position.z);
        if (rb != null) rb.position = boss.transform.position;
        Physics2D.SyncTransforms();
    }

    private bool TryValidateSideTeleX(float candX, float playerY, float minX, float maxX, float minSepFromSelf, out float spawnY)
    {
        spawnY = boss.ArenaBounds.IsResolved ? boss.ArenaBounds.FloorY + 3.41f : boss.SpawnPosition.y;
        if (candX < minX || candX > maxX) return false;
        if (Mathf.Abs(candX - boss.transform.position.x) < minSepFromSelf) return false;

        LayerMask terrainMask = boss.TerrainLayerMask;
        if (terrainMask == 0) return true;

        RaycastHit2D floorHit = Physics2D.Raycast(new Vector2(candX, playerY + 2.5f), Vector2.down, 12f, terrainMask);
        if (floorHit.collider == null) return false;

        spawnY = floorHit.point.y + 3.41f;
        return true;
    }
}
