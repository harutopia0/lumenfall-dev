using System;
using UnityEngine;

/// <summary>
/// Hollow Knight-style camera target tracker handling directional look-ahead, dash lead,
/// smooth lock-zone damping transitions, hero-sticking deadzones, and fall-catcher tracking.
/// </summary>
[Serializable]
public class CameraTarget
{
    public enum TargetMode
    {
        FollowHero = 0,
        LockZone = 1,
        Free = 2
    }

    [Header("Damping & Transition")]
    [SerializeField] private float dampTimeNormal = 0.075f;
    [SerializeField] private float dampTimeSlow = 0.5f;
    [SerializeField] private float slowTime = 0.5f;
    [SerializeField] private float snapDistance = 0.15f;

    [Header("Directional Look-Ahead")]
    [SerializeField] private float xLookAhead = 1f;
    [SerializeField] private float xOffsetSpeed = 6f;
    [SerializeField] private float dashLookAhead = 1.5f;
    [SerializeField] private float superDashLookAhead = 6f;

    [Header("Fall Catcher")]
    [SerializeField] private float fallCatcherAccel = 80f;
    [SerializeField] private float fallCatcherMaxSpeed = 25f;
    [SerializeField] private float fallStickOffsetY = 0.1f;

    public TargetMode Mode { get; private set; } = TargetMode.FollowHero;
    public Vector2 Position { get; private set; }
    public float XOffset { get; private set; }
    public float DashOffset { get; private set; }
    public bool FallStick { get; private set; }
    public float FallCatcher { get; private set; }

    private float velocityX;
    private float velocityY;
    private float dampTimeX;
    private float dampTimeY;
    private float slowTimer;

    private float xLockMin;
    private float xLockMax;
    private float yLockMin;
    private float yLockMax;

    private bool stickToHeroX;
    private bool stickToHeroY;
    private Vector2 heroPrevPos;

    /// <summary>
    /// Updates active lock bounds (e.g. if viewport aspect changes) without resetting transition timers.
    /// </summary>
    public void SetLockBounds(float xMin, float xMax, float yMin, float yMax)
    {
        xLockMin = xMin;
        xLockMax = xMax;
        yLockMin = yMin;
        yLockMax = yMax;
    }

    /// <summary>
    /// Enters a camera lock zone, either snapping immediately or blending smoothly via <see cref="dampTimeSlow"/>.
    /// </summary>
    public void EnterLockZone(float xMin, float xMax, float yMin, float yMax, Vector2 heroAimPos, bool instant)
    {
        SetLockBounds(xMin, xMax, yMin, yMax);
        Mode = TargetMode.LockZone;

        if (instant)
        {
            Position = new Vector2(
                Mathf.Clamp(Position.x, xLockMin, xLockMax),
                Mathf.Clamp(Position.y, yLockMin, yLockMax));
            velocityX = 0f;
            velocityY = 0f;
            dampTimeX = dampTimeNormal;
            dampTimeY = dampTimeNormal;
            slowTimer = 0f;
            stickToHeroX = true;
            stickToHeroY = true;
            FallStick = false;
            FallCatcher = 0f;
            return;
        }

        bool snapX = Mathf.Abs(Position.x - heroAimPos.x) <= snapDistance && heroAimPos.x >= xLockMin && heroAimPos.x <= xLockMax;
        bool snapY = Mathf.Abs(Position.y - heroAimPos.y) <= snapDistance && heroAimPos.y >= yLockMin && heroAimPos.y <= yLockMax;
        stickToHeroX = snapX;
        stickToHeroY = snapY;
        dampTimeX = snapX ? dampTimeNormal : dampTimeSlow;
        dampTimeY = snapY ? dampTimeNormal : dampTimeSlow;
        slowTimer = (dampTimeX > dampTimeNormal || dampTimeY > dampTimeNormal) ? slowTime : 0f;
    }

    /// <summary>
    /// Exits lock-zone mode back to free-follow (or frozen <see cref="TargetMode.Free"/>) with smooth slow damping when off-target.
    /// </summary>
    public void ExitLockZone(Vector2 heroAimPos, bool freezeMode)
    {
        Mode = freezeMode ? TargetMode.Free : TargetMode.FollowHero;
        FallStick = false;
        FallCatcher = 0f;
        bool snapX = Mathf.Abs(Position.x - heroAimPos.x) <= snapDistance;
        bool snapY = Mathf.Abs(Position.y - heroAimPos.y) <= snapDistance;
        stickToHeroX = snapX;
        stickToHeroY = snapY;
        dampTimeX = snapX ? dampTimeNormal : dampTimeSlow;
        dampTimeY = snapY ? dampTimeNormal : dampTimeSlow;
        slowTimer = (dampTimeX > dampTimeNormal || dampTimeY > dampTimeNormal) ? slowTime : 0f;
    }

    /// <summary>
    /// Freezes target tracking in place during scene fade-out (<c>export_alt</c> <c>CameraTarget.FreezeInPlace</c> parity).
    /// </summary>
    public void FreezeInPlace()
    {
        Mode = TargetMode.Free;
    }

    /// <summary>
    /// Initializes tracker position and directional offset immediately on room entry or camera snap.
    /// </summary>
    public void PositionToStart(
        Vector2 heroAimPos,
        bool facingRight,
        bool forceDirect,
        bool hasLock,
        float xMin,
        float xMax,
        float yMin,
        float yMax)
    {
        velocityX = 0f;
        velocityY = 0f;
        FallCatcher = 0f;
        FallStick = false;
        DashOffset = 0f;
        dampTimeX = dampTimeNormal;
        dampTimeY = dampTimeNormal;
        slowTimer = 0f;

        if (hasLock)
        {
            SetLockBounds(xMin, xMax, yMin, yMax);
            Mode = TargetMode.LockZone;
            Position = new Vector2(
                Mathf.Clamp(heroAimPos.x, xLockMin, xLockMax),
                Mathf.Clamp(heroAimPos.y, yLockMin, yLockMax));
        }
        else
        {
            Mode = TargetMode.FollowHero;
            Position = heroAimPos;
        }

        float targetXOffset = forceDirect ? 0f : (facingRight ? xLookAhead : -xLookAhead);
        if (hasLock)
        {
            float num = Position.x;
            if (heroAimPos.x < xLockMin && facingRight)
            {
                targetXOffset = heroAimPos.x - num + 1f;
            }
            if (heroAimPos.x > xLockMax && !facingRight)
            {
                targetXOffset = heroAimPos.x - num - 1f;
            }
            if (num + targetXOffset > xLockMax)
            {
                targetXOffset = xLockMax - num;
            }
            if (num + targetXOffset < xLockMin)
            {
                targetXOffset = xLockMin - num;
            }
        }

        XOffset = Mathf.Clamp(targetXOffset, -xLookAhead, xLookAhead);
        stickToHeroX = true;
        stickToHeroY = true;
        heroPrevPos = heroAimPos;
    }

    /// <summary>
    /// Advances target tracking, look-ahead, dash-lead, and fall-catcher logic for the current frame.
    /// </summary>
    public void UpdateTarget(
        Vector2 heroAimPos,
        bool facingRight,
        bool isDashing,
        bool isSuperDashing,
        bool isFalling,
        bool isQuaking,
        bool isTransitioning,
        float heroVelocityX,
        ref float cameraPosY,
        float deltaTime)
    {
        if (Mode == TargetMode.Free || deltaTime <= 0f) return;

        StepDampTime(deltaTime);

        Vector2 dest = heroAimPos;
        if (Mode == TargetMode.LockZone)
        {
            dest.x = Mathf.Clamp(dest.x, xLockMin, xLockMax);
            dest.y = Mathf.Clamp(dest.y, yLockMin, yLockMax);
        }

        float posX = Mathf.SmoothDamp(Position.x, dest.x, ref velocityX, dampTimeX, Mathf.Infinity, deltaTime);
        float posY = Position.y;
        if (!FallStick && FallCatcher <= 0f)
        {
            posY = Mathf.SmoothDamp(Position.y, dest.y, ref velocityY, dampTimeY, Mathf.Infinity, deltaTime);
        }

        if ((heroPrevPos.x < posX && heroAimPos.x > posX) ||
            (heroPrevPos.x > posX && heroAimPos.x < posX) ||
            (posX >= heroAimPos.x - snapDistance && posX <= heroAimPos.x + snapDistance))
        {
            stickToHeroX = true;
        }

        if ((heroPrevPos.y < posY && heroAimPos.y > posY) ||
            (heroPrevPos.y > posY && heroAimPos.y < posY) ||
            (posY >= heroAimPos.y - snapDistance && posY <= heroAimPos.y + snapDistance))
        {
            stickToHeroY = true;
        }

        if (stickToHeroX)
        {
            if (Mode == TargetMode.FollowHero)
            {
                posX = heroAimPos.x;
            }
            else if (Mode == TargetMode.LockZone)
            {
                bool inRange = (heroAimPos.x >= xLockMin && heroAimPos.x <= xLockMax) ||
                               (heroAimPos.x <= xLockMax && heroAimPos.x >= posX) ||
                               (heroAimPos.x >= xLockMin && heroAimPos.x <= posX);
                if (inRange)
                {
                    posX = heroAimPos.x;
                }
            }
        }

        if (stickToHeroY)
        {
            if (Mode == TargetMode.FollowHero)
            {
                posY = heroAimPos.y;
            }
            else if (Mode == TargetMode.LockZone)
            {
                bool inRange = (heroAimPos.y >= yLockMin && heroAimPos.y <= yLockMax) ||
                               (heroAimPos.y <= yLockMax && heroAimPos.y >= posY) ||
                               (heroAimPos.y >= yLockMin && heroAimPos.y <= posY);
                if (inRange)
                {
                    posY = heroAimPos.y;
                }
            }
        }

        Position = new Vector2(posX, posY);

        UpdateLookAhead(heroAimPos, facingRight, deltaTime);
        UpdateDashOffset(heroAimPos, facingRight, isDashing, isSuperDashing, heroVelocityX);
        UpdateFallCatcher(heroAimPos, isFalling, isTransitioning, ref cameraPosY, deltaTime);

        if (isQuaking)
        {
            float quakeY = Mode == TargetMode.LockZone ? Mathf.Clamp(heroAimPos.y, yLockMin, yLockMax) : heroAimPos.y;
            Position = new Vector2(Position.x, quakeY);
        }

        heroPrevPos = heroAimPos;
    }

    private void StepDampTime(float deltaTime)
    {
        if (slowTimer > 0f)
        {
            slowTimer -= deltaTime;
            return;
        }

        float step = 0.42f * deltaTime;
        dampTimeX = Mathf.MoveTowards(dampTimeX, dampTimeNormal, step);
        dampTimeY = Mathf.MoveTowards(dampTimeY, dampTimeNormal, step);
    }

    private void UpdateLookAhead(Vector2 heroAimPos, bool facingRight, float deltaTime)
    {
        if (facingRight)
        {
            if (XOffset < xLookAhead)
            {
                XOffset += deltaTime * xOffsetSpeed;
            }
        }
        else if (XOffset > -xLookAhead)
        {
            XOffset -= deltaTime * xOffsetSpeed;
        }

        XOffset = Mathf.Clamp(XOffset, -xLookAhead, xLookAhead);

        if (Mode == TargetMode.LockZone)
        {
            float num = Position.x;
            if (heroAimPos.x < xLockMin && facingRight)
            {
                XOffset = heroAimPos.x - num + 1f;
            }
            if (heroAimPos.x > xLockMax && !facingRight)
            {
                XOffset = heroAimPos.x - num - 1f;
            }
            if (num + XOffset > xLockMax)
            {
                XOffset = xLockMax - num;
            }
            if (num + XOffset < xLockMin)
            {
                XOffset = xLockMin - num;
            }
            XOffset = Mathf.Clamp(XOffset, -xLookAhead, xLookAhead);
        }
    }

    private void UpdateDashOffset(Vector2 heroAimPos, bool facingRight, bool isDashing, bool isSuperDashing, float heroVelocityX)
    {
        if (isDashing && Mathf.Abs(heroVelocityX) > 5f)
        {
            DashOffset = facingRight ? dashLookAhead : -dashLookAhead;
        }
        else if (isSuperDashing)
        {
            DashOffset = facingRight ? superDashLookAhead : -superDashLookAhead;
        }
        else
        {
            DashOffset = 0f;
            return;
        }

        if (Mode == TargetMode.LockZone)
        {
            if (Position.x + DashOffset > xLockMax ||
                Position.x + DashOffset < xLockMin ||
                heroAimPos.x > xLockMax ||
                heroAimPos.x < xLockMin)
            {
                DashOffset = 0f;
            }
        }
    }

    private void UpdateFallCatcher(Vector2 heroAimPos, bool isFalling, bool isTransitioning, ref float cameraPosY, float deltaTime)
    {
        if (!isFalling)
        {
            FallCatcher = 0f;
            FallStick = false;
            return;
        }

        if (Mode != TargetMode.FollowHero && Mode != TargetMode.LockZone)
        {
            return;
        }

        if (cameraPosY > heroAimPos.y + fallStickOffsetY &&
            !FallStick &&
            !isTransitioning &&
            (Mode != TargetMode.LockZone || cameraPosY - fallStickOffsetY >= yLockMin))
        {
            cameraPosY -= FallCatcher * deltaTime;
            if (Mode == TargetMode.LockZone && cameraPosY < yLockMin)
            {
                cameraPosY = yLockMin;
            }
            if (FallCatcher < fallCatcherMaxSpeed)
            {
                FallCatcher = Mathf.Min(fallCatcherMaxSpeed, FallCatcher + fallCatcherAccel * deltaTime);
            }
            if (cameraPosY < heroAimPos.y + fallStickOffsetY)
            {
                FallStick = true;
            }
            Position = new Vector2(Position.x, cameraPosY);
        }

        if (FallStick)
        {
            FallCatcher = 0f;
            if (heroAimPos.y + fallStickOffsetY >= yLockMin || Mode != TargetMode.LockZone)
            {
                cameraPosY = heroAimPos.y + fallStickOffsetY;
            }
            if (Mode == TargetMode.LockZone && cameraPosY < yLockMin)
            {
                cameraPosY = yLockMin;
            }
            Position = new Vector2(Position.x, cameraPosY);
        }
    }
}
