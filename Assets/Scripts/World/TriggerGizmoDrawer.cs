using UnityEngine;

/// <summary>
/// Shared Scene-view gizmo rendering utility for world trigger colliders and target marker connectors.
/// </summary>
public static class TriggerGizmoDrawer
{
    /// <summary>
    /// Draws a collider wireframe (plus optional translucent fill when selected) and optional line to <paramref name="connectorTarget"/>.
    /// Returns the world-space center used for labels and connectors.
    /// </summary>
    public static Vector3 DrawTriggerGizmo(
        Transform transform,
        Collider2D col,
        Color wireColor,
        Color fillColor,
        bool drawFill,
        Transform connectorTarget,
        Color connectorColor)
    {
        Vector3 worldCenter = transform.position;

        if (col is BoxCollider2D box)
        {
            Matrix4x4 prevMatrix = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;

            if (drawFill)
            {
                Gizmos.color = fillColor;
                Gizmos.DrawCube(box.offset, box.size);
            }

            Gizmos.color = wireColor;
            Gizmos.DrawWireCube(box.offset, box.size);
            Gizmos.matrix = prevMatrix;

            worldCenter = transform.TransformPoint(box.offset);
        }
        else if (col != null)
        {
            Bounds bounds = col.bounds;
            worldCenter = bounds.center;

            if (drawFill)
            {
                Gizmos.color = fillColor;
                Gizmos.DrawCube(bounds.center, bounds.size);
            }

            Gizmos.color = wireColor;
            Gizmos.DrawWireCube(bounds.center, bounds.size);
        }
        else
        {
            if (drawFill)
            {
                Gizmos.color = fillColor;
                Gizmos.DrawCube(worldCenter, Vector3.one);
            }

            Gizmos.color = wireColor;
            Gizmos.DrawWireCube(worldCenter, Vector3.one);
        }

        if (connectorTarget != null)
        {
            Gizmos.color = connectorColor;
            Gizmos.DrawLine(worldCenter, connectorTarget.position);
        }

        return worldCenter;
    }
}
