using System;
using UnityEngine;
using UnityEngine.Audio;
using Lumenfall.Core;

/// <summary>
/// Per-room configuration component for Lumenfall's URP 2D pipeline.
/// Tracks room visits, MapZone transitions, optional AudioMixer snapshots, and optional camera-edge black borders.
/// </summary>
public class RoomSceneSettings : MonoBehaviour
{
    public enum RoomSceneType
    {
        Gameplay,
        Menu,
        Cutscene
    }

    [Flags]
    public enum BorderMask
    {
        None = 0,
        Top = 1,
        Bottom = 2,
        Left = 4,
        Right = 8,
        All = Top | Bottom | Left | Right
    }

    [Header("Room Identity")]
    public RoomSceneType sceneType = RoomSceneType.Gameplay;
    public MapZone mapZone = MapZone.GlowcapCaverns;
    public bool manualMapTrigger;

    [Header("Audio Snapshots (Optional)")]
    public AudioMixerSnapshot atmosSnapshot;
    public AudioMixerSnapshot musicSnapshot;
    public float snapshotTransitionTime = 0.5f;

    [Header("Scene Borders (Optional)")]
    public bool generateSceneBorders;
    public BorderMask sceneBordersMask = BorderMask.All;
    [SerializeField] private float borderThickness = 20f;

    private static Sprite cachedBorderSprite;

    private void OnEnable()
    {
        EventBus.Subscribe<RoomFinishedEnteringEvent>(OnRoomFinishedEntering);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<RoomFinishedEnteringEvent>(OnRoomFinishedEntering);
    }

    private void Start()
    {
        if (generateSceneBorders)
        {
            BuildSceneBorders();
        }
    }

    private void OnRoomFinishedEntering(RoomFinishedEnteringEvent evt)
    {
        if (evt.SceneName != gameObject.scene.name) return;

        if (sceneType == RoomSceneType.Gameplay && !manualMapTrigger)
        {
            SceneData.Instance.MarkSceneVisited(gameObject.scene.name);
        }

        if (atmosSnapshot != null)
        {
            atmosSnapshot.TransitionTo(snapshotTransitionTime);
        }

        if (musicSnapshot != null)
        {
            musicSnapshot.TransitionTo(snapshotTransitionTime);
        }
    }

    private void BuildSceneBorders()
    {
        CameraLockArea[] areas = FindObjectsByType<CameraLockArea>(FindObjectsInactive.Exclude);
        CameraLockArea matchedArea = null;
        foreach (CameraLockArea area in areas)
        {
            if (area != null && area.gameObject.scene == gameObject.scene)
            {
                matchedArea = area;
                break;
            }
        }

        if (matchedArea == null) return;

        float minX = matchedArea.MinX;
        float maxX = matchedArea.MaxX;
        float minY = matchedArea.MinY;
        float maxY = matchedArea.MaxY;
        float width = Mathf.Max(1f, maxX - minX);
        float height = Mathf.Max(1f, maxY - minY);
        float centerX = (minX + maxX) * 0.5f;
        float centerY = (minY + maxY) * 0.5f;

        if ((sceneBordersMask & BorderMask.Left) != 0)
        {
            CreateBorderStrip("Border_Left", new Vector3(minX - borderThickness * 0.5f, centerY, 0f), new Vector2(borderThickness, height + borderThickness * 2f));
        }
        if ((sceneBordersMask & BorderMask.Right) != 0)
        {
            CreateBorderStrip("Border_Right", new Vector3(maxX + borderThickness * 0.5f, centerY, 0f), new Vector2(borderThickness, height + borderThickness * 2f));
        }
        if ((sceneBordersMask & BorderMask.Top) != 0)
        {
            CreateBorderStrip("Border_Top", new Vector3(centerX, maxY + borderThickness * 0.5f, 0f), new Vector2(width + borderThickness * 2f, borderThickness));
        }
        if ((sceneBordersMask & BorderMask.Bottom) != 0)
        {
            CreateBorderStrip("Border_Bottom", new Vector3(centerX, minY - borderThickness * 0.5f, 0f), new Vector2(width + borderThickness * 2f, borderThickness));
        }
    }

    private void CreateBorderStrip(string stripName, Vector3 worldPos, Vector2 size)
    {
        Transform existing = transform.Find(stripName);
        GameObject strip = existing != null ? existing.gameObject : new GameObject(stripName);
        strip.transform.SetParent(transform, false);
        strip.transform.position = worldPos;
        strip.transform.localScale = new Vector3(size.x, size.y, 1f);

        SpriteRenderer sr = strip.GetComponent<SpriteRenderer>();
        if (sr == null)
        {
            sr = strip.AddComponent<SpriteRenderer>();
        }

        sr.sprite = GetOrCreateBorderSprite();
        sr.color = Color.black;
        sr.sortingOrder = 500;
    }

    private static Sprite GetOrCreateBorderSprite()
    {
        if (cachedBorderSprite != null) return cachedBorderSprite;

        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        cachedBorderSprite = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        return cachedBorderSprite;
    }
}
