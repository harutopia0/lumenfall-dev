using UnityEngine;

/// <summary>
/// Four-way perimeter crawling state for Tiktik archetype (<see cref="Enemy_SurfaceCrawler"/>),
/// ported directly from <c>export_alt/Climber.cs</c> with foot-origin <c>StickToGround()</c>,
/// <c>FireRayLocal</c> corner detection, <c>spinTime = 0.25</c>, and <c>constrain</c> anti-drift.
/// </summary>
public class Enemy_SurfaceCrawlState : EnemyState
{
    private enum Direction
    {
        Right = 0,
        Down = 1,
        Left = 2,
        Up = 3
    }

    private readonly float wallRayPadding = 0.1f;
    private readonly Vector2 constrain = new Vector2(0.1f, 0.1f);
    private readonly float spinTime;
    private readonly float minTurnDistance;
    private readonly LayerMask surfaceLayer;
    private readonly bool clockwise;

    private BoxCollider2D boxCol;
    private Direction currentDirection;
    private Vector2 previousPos;
    private Vector2 previousTurnPos;

    private bool isTurning;
    private bool turnClockwiseFlag;
    private bool tweenPosFlag;
    private float turnElapsed;
    private float startRotZ;
    private float targetRotZ;
    private Vector2 startWrapPos;
    private Vector2 targetWrapPos;

    /// <summary>Gets whether a smooth 90-degree corner rotation is currently in progress.</summary>
    public bool IsTurning => isTurning;

    public Enemy_SurfaceCrawlState(
        Enemy enemy,
        StateMachine stateMachine,
        string animBoolName,
        LayerMask surfaceLayer,
        bool crawlClockwise = true,
        float wallRayDistance = 0.65f,
        float groundRayDistance = 0.75f,
        float forwardFootOffset = 0.4f,
        float cornerWrapStep = 0.25f,
        float turnCooldown = 0.09f,
        float surfaceAdhesionSpeed = 1.5f,
        float spinTime = 0.25f,
        float minTurnDistance = 0.25f) : base(enemy, stateMachine, animBoolName)
    {
        this.surfaceLayer = surfaceLayer;
        this.clockwise = crawlClockwise;
        this.spinTime = Mathf.Max(0f, spinTime);
        this.minTurnDistance = Mathf.Max(0f, minTurnDistance);
    }

    public override void Enter()
    {
        base.Enter();
        boxCol = enemy.BodyCollider as BoxCollider2D;
        isTurning = false;

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        StickToGround();
        ResolveInitialDirection();
        previousPos = rb != null ? rb.position : (Vector2)enemy.transform.position;
        previousTurnPos = previousPos - (GetVelocity(currentDirection).normalized * minTurnDistance);

        if (rb != null)
        {
            rb.linearVelocity = GetVelocity(currentDirection);
        }
        enemy.EnemyAudio?.SetMovementLoop(true);
    }

    public override void Exit()
    {
        enemy.EnemyAudio?.SetMovementLoop(false);
        base.Exit();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        if (rb == null) return;

        if (isTurning)
        {
            AdvanceCornerSpin(Time.fixedDeltaTime);
            return;
        }

        Vector2 curPos = rb.position;
        bool constrained = false;
        if (Mathf.Abs(curPos.x - previousPos.x) > constrain.x)
        {
            curPos.x = previousPos.x;
            constrained = true;
        }
        if (Mathf.Abs(curPos.y - previousPos.y) > constrain.y)
        {
            curPos.y = previousPos.y;
            constrained = true;
        }
        if (constrained)
        {
            enemy.transform.position = new Vector3(curPos.x, curPos.y, enemy.transform.position.z);
            rb.position = curPos;
        }
        else
        {
            previousPos = curPos;
        }

        if (Vector2.Distance(previousTurnPos, curPos) >= minTurnDistance)
        {
            if (!CheckGround())
            {
                BeginTurn(clockwise, tweenPos: false);
                return;
            }
            if (CheckWall())
            {
                BeginTurn(!clockwise, tweenPos: true);
                return;
            }
        }

        rb.linearVelocity = GetVelocity(currentDirection);
    }

    private void ResolveInitialDirection()
    {
        float z = ((enemy.transform.eulerAngles.z % 360f) + 360f) % 360f;
        if (z >= 45f && z <= 135f)
            currentDirection = clockwise ? Direction.Up : Direction.Down;
        else if (z >= 135f && z <= 225f)
            currentDirection = clockwise ? Direction.Left : Direction.Right;
        else if (z >= 225f && z <= 315f)
            currentDirection = clockwise ? Direction.Down : Direction.Up;
        else
            currentDirection = clockwise ? Direction.Right : Direction.Left;
    }

    private void StickToGround()
    {
        RaycastHit2D hit = FireRayLocal(Vector2.down, 2f);
        if (hit.collider != null)
        {
            enemy.transform.position = new Vector3(hit.point.x, hit.point.y, enemy.transform.position.z);
            if (rb != null) rb.position = hit.point;
            Physics2D.SyncTransforms();
        }
    }

    private RaycastHit2D FireRayLocal(Vector2 direction, float length)
    {
        Vector2 localOrigin = boxCol != null ? boxCol.offset : Vector2.zero;
        Vector2 worldOrigin = enemy.transform.TransformPoint(localOrigin);
        Vector2 worldDir = enemy.transform.TransformDirection(direction);
        return Physics2D.Raycast(worldOrigin, worldDir, length, surfaceLayer);
    }

    private bool CheckGround()
    {
        return FireRayLocal(Vector2.down, 1f).collider != null;
    }

    private bool CheckWall()
    {
        float halfW = boxCol != null ? boxCol.size.x * 0.5f : 0.55f;
        return FireRayLocal(clockwise ? Vector2.right : Vector2.left, halfW + wallRayPadding).collider != null;
    }

    private void BeginTurn(bool turnCw, bool tweenPos)
    {
        turnClockwiseFlag = turnCw;
        tweenPosFlag = tweenPos;
        turnElapsed = 0f;
        startRotZ = enemy.transform.eulerAngles.z;
        targetRotZ = startRotZ + (turnCw ? -90f : 90f);
        startWrapPos = rb != null ? rb.position : (Vector2)enemy.transform.position;
        targetWrapPos = startWrapPos + GetTweenPos(currentDirection);
        if (rb != null) rb.linearVelocity = Vector2.zero;

        if (spinTime <= 0f)
        {
            FinishTurn();
        }
        else
        {
            isTurning = true;
        }
    }

    private void AdvanceCornerSpin(float dt)
    {
        turnElapsed += dt;
        float t = Mathf.Clamp01(turnElapsed / spinTime);
        float angle = Mathf.Lerp(startRotZ, targetRotZ, t);
        Quaternion rot = Quaternion.Euler(0f, 0f, angle);
        Vector2 pos = tweenPosFlag ? Vector2.Lerp(startWrapPos, targetWrapPos, t) : startWrapPos;

        enemy.transform.SetPositionAndRotation(new Vector3(pos.x, pos.y, enemy.transform.position.z), rot);
        if (rb != null)
        {
            rb.position = pos;
            rb.rotation = angle;
            rb.linearVelocity = Vector2.zero;
        }

        if (t >= 1f)
        {
            FinishTurn();
        }
    }

    private void FinishTurn()
    {
        float snapped = Mathf.Round(targetRotZ / 90f) * 90f;
        Quaternion finalRot = Quaternion.Euler(0f, 0f, snapped);
        Vector2 finalPos = tweenPosFlag ? targetWrapPos : startWrapPos;

        enemy.transform.SetPositionAndRotation(new Vector3(finalPos.x, finalPos.y, enemy.transform.position.z), finalRot);
        int dirIdx = (int)currentDirection + (turnClockwiseFlag ? 1 : -1);
        if (dirIdx < 0) dirIdx = 3;
        else if (dirIdx > 3) dirIdx = 0;
        currentDirection = (Direction)dirIdx;

        if (rb != null)
        {
            rb.position = finalPos;
            rb.rotation = snapped;
            rb.linearVelocity = GetVelocity(currentDirection);
        }
        Physics2D.SyncTransforms();

        previousPos = finalPos;
        previousTurnPos = finalPos;
        isTurning = false;
    }

    private Vector2 GetVelocity(Direction dir)
    {
        float spd = enemy.MoveSpeed;
        switch (dir)
        {
            case Direction.Right: return new Vector2(spd, 0f);
            case Direction.Down: return new Vector2(0f, -spd);
            case Direction.Left: return new Vector2(-spd, 0f);
            case Direction.Up: return new Vector2(0f, spd);
            default: return Vector2.zero;
        }
    }

    private Vector2 GetTweenPos(Direction dir)
    {
        float halfW = boxCol != null ? boxCol.size.x * 0.5f : 0.55f;
        float halfH = boxCol != null ? boxCol.size.y * 0.5f : 0.46f;
        switch (dir)
        {
            case Direction.Right:
                return new Vector2(halfW + wallRayPadding, clockwise ? halfH : -halfH);
            case Direction.Up:
                return new Vector2(clockwise ? -halfW : halfW, halfH + wallRayPadding);
            case Direction.Down:
                return new Vector2(clockwise ? halfW : -halfW, -halfH - wallRayPadding);
            case Direction.Left:
                return new Vector2(-halfW - wallRayPadding, clockwise ? -halfH : halfH);
            default:
                return Vector2.zero;
        }
    }
}
