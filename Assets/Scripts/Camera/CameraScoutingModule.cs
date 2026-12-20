using System;
using UnityEngine;

/// <summary>
/// Evaluates look-up and look-down vertical camera scouting offsets while standing still.
/// </summary>
[Serializable]
public class CameraScoutingModule
{
    [Tooltip("Enables looking up or down by holding vertical input while standing still.")]
    [SerializeField] private bool enableScouting = true;

    [Tooltip("Vertical camera pan distance when looking up.")]
    [SerializeField] private float lookUpDistance = 6f;

    [Tooltip("Vertical camera pan distance when looking down.")]
    [SerializeField] private float lookDownDistance = 6f;

    [Tooltip("Hold duration in seconds before scouting pan begins (0.85s matches export_alt LOOK_DELAY).")]
    [SerializeField] private float scoutHoldTime = 0.85f;

    private float lookUpTimer;
    private float lookDownTimer;

    /// <summary>Gets the active vertical look direction (-1 down, 0 none, +1 up).</summary>
    public int ActiveLookDirection { get; private set; }

    /// <summary>
    /// Clears pending scouting timers and active look direction immediately (for example on camera snap).
    /// </summary>
    public void Reset()
    {
        lookUpTimer = 0f;
        lookDownTimer = 0f;
        ActiveLookDirection = 0;
    }

    /// <summary>
    /// Evaluates the vertical <c>lookOffset</c> relative to <paramref name="heroAimPos"/>
    /// (<c>export_alt</c> <c>CameraController</c> parity: <c>heroPos.y - camTargetPos.y +/- 6f</c>).
    /// </summary>
    public float Evaluate(float deltaTime, Player player, Rigidbody2D targetRb, Vector2 heroAimPos, Vector2 cameraTargetPos)
    {
        if (!enableScouting)
        {
            ActiveLookDirection = 0;
            return 0f;
        }

        int dir;
        if (player != null)
        {
            dir = player.IsLookingUp ? 1 : (player.IsLookingDown ? -1 : 0);
        }
        else
        {
            ReadScoutingState(player, targetRb, out Vector2 inputDir, out bool isStandingStill);
            dir = UpdateHoldDirection(deltaTime, isStandingStill, inputDir.y);
        }

        ActiveLookDirection = dir;
        if (dir > 0)
        {
            return heroAimPos.y - cameraTargetPos.y + lookUpDistance;
        }
        if (dir < 0)
        {
            return heroAimPos.y - cameraTargetPos.y - lookDownDistance;
        }

        return 0f;
    }

    private static void ReadScoutingState(Player player, Rigidbody2D targetRb, out Vector2 inputDir, out bool isStandingStill)
    {
        bool isGrounded = true;
        if (player != null)
        {
            inputDir = player.moveInput;
            isGrounded = player.groundDetected;
        }
        else
        {
            inputDir = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (targetRb != null) isGrounded = Mathf.Abs(targetRb.linearVelocity.y) < 0.1f;
        }

        isStandingStill = isGrounded && (targetRb == null || Mathf.Abs(targetRb.linearVelocity.x) < 0.3f);
    }

    private int UpdateHoldDirection(float deltaTime, bool isStandingStill, float inputY)
    {
        if (isStandingStill && inputY > 0.5f)
        {
            lookUpTimer += deltaTime;
            lookDownTimer = 0f;
            return lookUpTimer >= scoutHoldTime ? 1 : 0;
        }

        if (isStandingStill && inputY < -0.5f)
        {
            lookDownTimer += deltaTime;
            lookUpTimer = 0f;
            return lookDownTimer >= scoutHoldTime ? -1 : 0;
        }

        lookUpTimer = 0f;
        lookDownTimer = 0f;
        return 0;
    }
}
