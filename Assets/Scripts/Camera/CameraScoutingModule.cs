using System;
using UnityEngine;

[Serializable]
public class CameraScoutingModule
{
    [SerializeField] private bool enableScouting = true;

    [SerializeField] private float lookUpDistance = 3.5f;

    [SerializeField] private float lookDownDistance = 3.5f;

    [SerializeField] private float scoutHoldTime = 0.5f;

    [SerializeField] private float scoutSmoothSpeed = 4f;

    private float lookUpTimer;
    private float lookDownTimer;
    private float currentOffsetY;

    public void Reset()
    {
        lookUpTimer = 0f;
        lookDownTimer = 0f;
        currentOffsetY = 0f;
    }

    public float Evaluate(float deltaTime, Player player, Rigidbody2D targetRb)
    {
        if (!enableScouting)
        {
            currentOffsetY = 0f;
            return 0f;
        }

        Vector2 inputDir;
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

        bool isStandingStill = isGrounded && (targetRb == null || Mathf.Abs(targetRb.linearVelocity.x) < 0.3f);
        float targetScoutY = 0f;

        if (isStandingStill && inputDir.y > 0.5f)
        {
            lookUpTimer += deltaTime;
            lookDownTimer = 0f;
            if (lookUpTimer >= scoutHoldTime)
            {
                targetScoutY = lookUpDistance;
            }
        }
        else if (isStandingStill && inputDir.y < -0.5f)
        {
            lookDownTimer += deltaTime;
            lookUpTimer = 0f;
            if (lookDownTimer >= scoutHoldTime)
            {
                targetScoutY = -lookDownDistance;
            }
        }
        else
        {
            lookUpTimer = 0f;
            lookDownTimer = 0f;
        }

        currentOffsetY = Mathf.MoveTowards(currentOffsetY, targetScoutY, scoutSmoothSpeed * deltaTime);
        return currentOffsetY;
    }
}
