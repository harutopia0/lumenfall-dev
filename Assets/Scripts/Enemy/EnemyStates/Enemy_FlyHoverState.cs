using System;
using UnityEngine;

/// <summary>
/// Airborne idle/hover state that patrols near spawn horizontally while continuously
/// restoring hover altitude and maintaining safe clearance above ground geometry.
/// </summary>
public class Enemy_FlyHoverState : EnemyState
{
    private const float PatrolSpeedFactor = 0.6f;
    private const float HorizontalReturnMultiplier = 1.25f;
    private const float GroundClearanceDistance = 2.6f;
    private const float VerticalReturnGain = 1.6f;
    private const float MaxReturnSpeedFactor = 0.85f;
    private const float GroundClearanceLiftSpeed = 1.8f;

    private readonly float wanderRadius;
    private readonly float bobAmplitude;
    private readonly float bobFrequency;
    private readonly Action<Transform> onPlayerDetected;

    private float hoverTimer;
    private float horizontalDir = 1f;

    /// <summary>
    /// Initializes an airborne hover patrol state.
    /// </summary>
    /// <param name="enemy">Owning enemy controller.</param>
    /// <param name="stateMachine">Parent state machine.</param>
    /// <param name="animBoolName">Animator bool active while hovering.</param>
    /// <param name="onPlayerDetected">Callback invoked with player transform upon aggro detection.</param>
    /// <param name="wanderRadius">Maximum horizontal patrol distance from spawn point.</param>
    /// <param name="bobAmplitude">Vertical sinusoidal bob speed amplitude.</param>
    /// <param name="bobFrequency">Oscillation frequency in radians per second.</param>
    public Enemy_FlyHoverState(
        Enemy enemy,
        StateMachine stateMachine,
        string animBoolName,
        Action<Transform> onPlayerDetected,
        float wanderRadius = 2.5f,
        float bobAmplitude = 0.6f,
        float bobFrequency = 2.5f) : base(enemy, stateMachine, animBoolName)
    {
        this.onPlayerDetected = onPlayerDetected;
        this.wanderRadius = wanderRadius;
        this.bobAmplitude = bobAmplitude;
        this.bobFrequency = bobFrequency;
    }

    /// <summary>
    /// Ensures zero gravity for airborne hovering and preserves facing patrol sign.
    /// </summary>
    public override void Enter()
    {
        base.Enter();
        if (rb != null) rb.gravityScale = 0f;
        horizontalDir = enemy.facingDir;
        enemy.EnemyAudio?.SetMovementLoop(true);
    }

    public override void Exit()
    {
        enemy.EnemyAudio?.SetMovementLoop(false);
        base.Exit();
    }

    /// <summary>
    /// Checks for player aggro and maintains hover patrol velocity around spawn.
    /// </summary>
    public override void Update()
    {
        base.Update();

        if (enemy.TryDetectPlayer(out Transform playerTarget))
        {
            onPlayerDetected?.Invoke(playerTarget);
            return;
        }

        hoverTimer += Time.deltaTime;
        Vector2 targetVel = ComputeHoverVelocity();
        enemy.SetMovementVelocity(targetVel.x, targetVel.y);
    }

    private Vector2 ComputeHoverVelocity()
    {
        float vx = ComputeHorizontalPatrolVelocity();
        float vy = ComputeVerticalHoverVelocity();
        return new Vector2(vx, vy);
    }

    private float ComputeHorizontalPatrolVelocity()
    {
        float deltaX = enemy.transform.position.x - enemy.SpawnPosition.x;
        float absDeltaX = Mathf.Abs(deltaX);

        if (absDeltaX > wanderRadius * HorizontalReturnMultiplier)
        {
            horizontalDir = -Mathf.Sign(deltaX);
            return horizontalDir * enemy.MoveSpeed;
        }

        if (enemy.wallDetected || (absDeltaX >= wanderRadius && Mathf.Approximately(Mathf.Sign(deltaX), horizontalDir)))
        {
            horizontalDir = -horizontalDir;
        }

        return horizontalDir * enemy.MoveSpeed * PatrolSpeedFactor;
    }

    private float ComputeVerticalHoverVelocity()
    {
        float targetAltitudeY = enemy.SpawnPosition.y;
        float clearance = enemy.ProbeFloorClearance(GroundClearanceDistance);
        bool floorTooClose = clearance < GroundClearanceDistance;

        if (floorTooClose)
        {
            float clearanceDeficit = GroundClearanceDistance - clearance;
            targetAltitudeY = Mathf.Max(targetAltitudeY, enemy.transform.position.y + clearanceDeficit);
        }

        float altitudeError = targetAltitudeY - enemy.transform.position.y;
        float verticalRestore = altitudeError * VerticalReturnGain;
        if (floorTooClose)
        {
            verticalRestore = Mathf.Max(verticalRestore, GroundClearanceLiftSpeed);
        }

        float verticalBob = Mathf.Sin(hoverTimer * bobFrequency) * bobAmplitude;
        float maxVerticalSpeed = enemy.MoveSpeed * MaxReturnSpeedFactor;
        float vy = Mathf.Clamp(verticalRestore + verticalBob, -maxVerticalSpeed, maxVerticalSpeed);

        if (enemy.ceilingDetected && vy > 0f)
        {
            return Mathf.Min(0f, verticalBob);
        }

        return vy;
    }
}
