using UnityEngine;

/// <summary>
/// Resolves and clamps room-aware arena bounds using raycasts against ground geometry
/// (capped by <c>maxHalfWidth</c> and <c>maxCeilingHeight</c>) with optional Inspector Transform overrides.
/// </summary>
public struct EnemyArenaBounds
{
    public float MinX;
    public float MaxX;
    public float FloorY;
    public float CeilingY;
    public bool IsResolved;

    public static EnemyArenaBounds Resolve(
        Vector2 origin,
        float maxHalfWidth,
        float maxCeilingHeight,
        LayerMask groundMask,
        float horizontalMargin = 1.2f,
        float verticalMargin = 0.8f,
        Transform leftOverride = null,
        Transform rightOverride = null,
        Transform floorOverride = null,
        Transform ceilingOverride = null)
    {
        float halfW = Mathf.Max(2f, maxHalfWidth);
        float maxCeil = Mathf.Max(4f, maxCeilingHeight);

        float minX = origin.x - halfW + horizontalMargin;
        float maxX = origin.x + halfW - horizontalMargin;
        float floorY = origin.y - 2f;
        float ceilingY = origin.y + maxCeil - verticalMargin;

        if (groundMask != 0)
        {
            RaycastHit2D leftHit = Physics2D.Raycast(origin, Vector2.left, halfW, groundMask);
            if (leftHit.collider != null && leftHit.distance > 0.05f)
            {
                minX = Mathf.Max(minX, leftHit.point.x + horizontalMargin);
            }

            RaycastHit2D rightHit = Physics2D.Raycast(origin, Vector2.right, halfW, groundMask);
            if (rightHit.collider != null && rightHit.distance > 0.05f)
            {
                maxX = Mathf.Min(maxX, rightHit.point.x - horizontalMargin);
            }

            RaycastHit2D floorHit = Physics2D.Raycast(origin, Vector2.down, 25f, groundMask);
            if (floorHit.collider != null && floorHit.distance > 0.01f)
            {
                floorY = floorHit.point.y;
            }

            RaycastHit2D ceilHit = Physics2D.Raycast(origin, Vector2.up, maxCeil, groundMask);
            if (ceilHit.collider != null && ceilHit.distance > 0.05f)
            {
                ceilingY = ceilHit.point.y - verticalMargin;
            }
        }

        if (leftOverride != null) minX = leftOverride.position.x + horizontalMargin;
        if (rightOverride != null) maxX = rightOverride.position.x - horizontalMargin;
        if (floorOverride != null) floorY = floorOverride.position.y;
        if (ceilingOverride != null) ceilingY = ceilingOverride.position.y - verticalMargin;

        if (minX > maxX)
        {
            float mid = (minX + maxX) * 0.5f;
            minX = mid - 0.5f;
            maxX = mid + 0.5f;
        }
        if (ceilingY < floorY + 2f)
        {
            ceilingY = floorY + 2f;
        }

        return new EnemyArenaBounds
        {
            MinX = minX,
            MaxX = maxX,
            FloorY = floorY,
            CeilingY = ceilingY,
            IsResolved = true
        };
    }

    public float ClampX(float x) => Mathf.Clamp(x, MinX, MaxX);

    public float ClampY(float y, float minClearanceAboveFloor = 0f) =>
        Mathf.Clamp(y, FloorY + minClearanceAboveFloor, CeilingY);

    public Vector2 ClampPoint(Vector2 p, float minClearanceAboveFloor = 0f) =>
        new Vector2(ClampX(p.x), ClampY(p.y, minClearanceAboveFloor));
}
