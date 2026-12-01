using UnityEngine;

/// <summary>
/// Shared Scene-view player silhouette gizmo renderer used by <see cref="SpawnPoint"/> and <see cref="HazardRespawnMarker"/>.
/// </summary>
public class PlayerSilhouetteGizmoDrawer
{
    private const float GroundPivotRadius = 0.08f;

    private Mesh previewMesh;
    private Material silhouetteMaterial;
    private Sprite lastSprite;

    /// <summary>
    /// Searches the project Player prefab for an idle sprite when <paramref name="playerSprite"/> is unassigned.
    /// </summary>
    /// <param name="playerSprite">Reference sprite slot populated when a sprite is found.</param>
    public void AutoAssignPlayerSprite(ref Sprite playerSprite)
    {
#if UNITY_EDITOR
        if (playerSprite != null) return;

        string[] guids = UnityEditor.AssetDatabase.FindAssets("t:Prefab Player");
        foreach (string guid in guids)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;

            SpriteRenderer[] renderers = prefab.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (var sr in renderers)
            {
                if (sr.sprite != null)
                {
                    playerSprite = sr.sprite;
                    return;
                }
            }
        }
#endif
    }

    /// <summary>
    /// Rebuilds the quad preview mesh and UVs from <paramref name="playerSprite"/>.
    /// </summary>
    /// <param name="playerSprite">Source sprite whose bounds and pivot shape the gizmo quad.</param>
    public void RebuildMesh(Sprite playerSprite)
    {
        if (playerSprite == null) return;

        lastSprite = playerSprite;

        Rect rect = playerSprite.rect;
        Texture2D tex = playerSprite.texture;
        if (tex == null) return;

        float ppu = playerSprite.pixelsPerUnit;
        float w = rect.width / ppu;
        float h = rect.height / ppu;

        Vector2 pivot = playerSprite.pivot;
        float px = pivot.x / rect.width;
        float py = pivot.y / rect.height;

        float minX = -px * w;
        float maxX = (1f - px) * w;
        float minY = -py * h;
        float maxY = (1f - py) * h;

        float uMin = rect.xMin / tex.width;
        float uMax = rect.xMax / tex.width;
        float vMin = rect.yMin / tex.height;
        float vMax = rect.yMax / tex.height;

        if (previewMesh == null)
        {
            previewMesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
        }

        previewMesh.Clear();
        previewMesh.vertices = new Vector3[]
        {
            new Vector3(minX, minY, 0f),
            new Vector3(maxX, minY, 0f),
            new Vector3(maxX, maxY, 0f),
            new Vector3(minX, maxY, 0f)
        };

        previewMesh.uv = new Vector2[]
        {
            new Vector2(uMin, vMin),
            new Vector2(uMax, vMin),
            new Vector2(uMax, vMax),
            new Vector2(uMin, vMax)
        };

        previewMesh.triangles = new int[] { 0, 1, 2, 0, 2, 3 };
        previewMesh.RecalculateBounds();
    }

    /// <summary>
    /// Renders the textured silhouette quad and ground-pivot sphere gizmo at <paramref name="target"/>.
    /// </summary>
    /// <param name="target">Transform anchoring the gizmo position and rotation.</param>
    /// <param name="playerSprite">Sprite rendered onto the preview quad (auto-assigned if null).</param>
    /// <param name="visualOffset">Local visual offset applied relative to <paramref name="target"/>.</param>
    /// <param name="visualScale">XY scale applied to the silhouette quad.</param>
    /// <param name="gizmoColor">Tint color and alpha for the silhouette shader and wire sphere.</param>
    public void Draw(Transform target, ref Sprite playerSprite, Vector2 visualOffset, Vector2 visualScale, Color gizmoColor)
    {
        if (target == null) return;

        if (playerSprite == null)
        {
            AutoAssignPlayerSprite(ref playerSprite);
        }

        EnsureResources(playerSprite);

        if (playerSprite != null && previewMesh != null && silhouetteMaterial != null)
        {
            silhouetteMaterial.mainTexture = playerSprite.texture;
            silhouetteMaterial.SetColor("_Color", gizmoColor);

            Vector3 renderPos = target.position + (Vector3)visualOffset;
            Vector3 renderScale = new Vector3(visualScale.x, visualScale.y, 1f);
            Matrix4x4 matrix = Matrix4x4.TRS(renderPos, target.rotation, renderScale);

            for (int i = 0; i < silhouetteMaterial.passCount; i++)
            {
                if (silhouetteMaterial.SetPass(i))
                {
                    Graphics.DrawMeshNow(previewMesh, matrix);
                }
            }
        }

        Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 1f);
        Gizmos.DrawWireSphere(target.position, GroundPivotRadius);
    }

    /// <summary>
    /// Releases editor-only temporary <see cref="Mesh"/> and <see cref="Material"/> resources.
    /// </summary>
    public void Dispose()
    {
        if (previewMesh != null)
        {
            Object.DestroyImmediate(previewMesh);
            previewMesh = null;
        }

        if (silhouetteMaterial != null)
        {
            Object.DestroyImmediate(silhouetteMaterial);
            silhouetteMaterial = null;
        }
    }

    private void EnsureResources(Sprite playerSprite)
    {
        if (silhouetteMaterial == null)
        {
            Shader shader = Shader.Find("Custom/SpriteSilhouette");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            silhouetteMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        if (playerSprite != null && (previewMesh == null || lastSprite != playerSprite))
        {
            RebuildMesh(playerSprite);
        }
    }
}
