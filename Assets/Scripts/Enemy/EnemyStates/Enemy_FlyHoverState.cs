using System;
using UnityEngine;

/// <summary>
/// Airborne idle/hover state that patrols near spawn with gentle sinusoidal bobbing
/// until player aggro triggers engagement.
/// </summary>
public class Enemy_FlyHoverState : EnemyState
{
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
        Vector3 toSpawn = enemy.SpawnPosition - enemy.transform.position;
        if (toSpawn.magnitude > wanderRadius * 1.35f)
        {
            Vector2 returnDir = toSpawn.normalized;
            return returnDir * enemy.MoveSpeed;
        }

        if (enemy.wallDetected || Mathf.Abs(enemy.transform.position.x - enemy.SpawnPosition.x) >= wanderRadius)
        {
            float awayFromCenter = Mathf.Sign(enemy.transform.position.x - enemy.SpawnPosition.x);
            if (Mathf.Approximately(awayFromCenter, horizontalDir) || enemy.wallDetected)
            {
                horizontalDir = -horizontalDir;
            }
        }

        float verticalBob = Mathf.Sin(hoverTimer * bobFrequency) * bobAmplitude;
        return new Vector2(horizontalDir * enemy.MoveSpeed * 0.6f, verticalBob);
    }
}
