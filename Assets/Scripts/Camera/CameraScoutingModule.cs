using System;
using UnityEngine;

// Evaluates look-up and look-down vertical camera scouting offsets while standing still.
[Serializable]
public class CameraScoutingModule
{
    [Tooltip("Enables looking up or down by holding vertical input while standing still.")]
    [SerializeField] private bool enableScouting = true;

    [Tooltip("Vertical camera pan distance when looking up.")]
    [SerializeField] private float lookUpDistance = 3.5f;

    [Tooltip("Vertical camera pan distance when looking down.")]
    [SerializeField] private float lookDownDistance = 3.5f;

    [Tooltip("Hold duration in seconds before scouting pan begins.")]
    [SerializeField] private float scoutHoldTime = 0.5f;

    [Tooltip("Speed at which the camera pans into and returns from the scouting offset.")]
    [SerializeField] private float scoutSmoothSpeed = 4f;

    private float lookUpTimer;
    private float lookDownTimer;
    private float currentOffsetY;

    // Clears pending scouting timers and vertical offset immediately (e.g., on camera snap).
    public void Reset()
    {
        lookUpTimer = 0f;
        lookDownTimer = 0f;
        currentOffsetY = 0f;
    }

    // Updates hold timers and returns the smoothed vertical scouting offset for this frame.
    public float Evaluate(float deltaTime, Player player, Rigidbody2D targetRb)
    {
        if (!enableScouting)
        {
            currentOffsetY = 0f;
            return 0f;
        }

        ReadScoutingState(player, targetRb, out Vector2 inputDir, out bool isStandingStill);
        float targetScoutY = UpdateHoldTimers(deltaTime, isStandingStill, inputDir.y);

        currentOffsetY = Mathf.MoveTowards(currentOffsetY, targetScoutY, scoutSmoothSpeed * deltaTime);
        return currentOffsetY;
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

    private float UpdateHoldTimers(float deltaTime, bool isStandingStill, float inputY)
    {
        if (isStandingStill && inputY > 0.5f)
        {
            lookUpTimer += deltaTime;
            lookDownTimer = 0f;
            return lookUpTimer >= scoutHoldTime ? lookUpDistance : 0f;
        }

        if (isStandingStill && inputY < -0.5f)
        {
            lookDownTimer += deltaTime;
            lookUpTimer = 0f;
            return lookDownTimer >= scoutHoldTime ? -lookDownDistance : 0f;
        }

        lookUpTimer = 0f;
        lookDownTimer = 0f;
        return 0f;
    }
}
