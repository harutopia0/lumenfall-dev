using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DG.Tweening;
using Lumenfall.Core;

/// <summary>
/// Persistent HUD coordinator managing canvas camera binding and <see cref="EventBus"/>-driven HUD visibility and refresh.
/// </summary>
public class UIManager : PersistentSingleton<UIManager>
{
    [SerializeField] private Image fadeIn;

    /// <summary>
    /// Initializes persistent singleton state and binds child HUD canvases to the active main camera.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();
        if (instance != this) return;

        SetupCanvasCamera();
    }

    /// <summary>
    /// Binds child canvases to ScreenSpaceCamera using the active main camera without querying scene-specific controllers.
    /// </summary>
    public void SetupCanvasCamera()
    {
        Camera targetCamera = Camera.main;
        if (targetCamera == null) targetCamera = FindAnyObjectByType<Camera>();
        if (targetCamera == null) return;

        Canvas[] canvases = GetComponentsInChildren<Canvas>(true);
        foreach (Canvas c in canvases)
        {
            if (c.renderMode != RenderMode.ScreenSpaceCamera)
            {
                c.renderMode = RenderMode.ScreenSpaceCamera;
            }
            c.worldCamera = targetCamera;
        }
    }

    /// <summary>
    /// Shows or hides all child HUD canvases and triggers a HUD refresh when activated.
    /// </summary>
    /// <param name="active"><c>true</c> to show HUD canvases; <c>false</c> to hide them.</param>
    public void SetHUDActive(bool active)
    {
        Canvas[] canvases = GetComponentsInChildren<Canvas>(true);
        foreach (Canvas c in canvases)
        {
            c.enabled = active;
        }

        if (active)
        {
            RefreshHUD();
        }
    }

    /// <summary>
    /// Rebinds canvas cameras and broadcasts <see cref="HudRefreshRequestedEvent"/> so gameplay components re-publish HUD state.
    /// </summary>
    public void RefreshHUD()
    {
        SetupCanvasCamera();
        EventBus.Publish(new HudRefreshRequestedEvent());
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
        EventBus.Subscribe<HudVisibilityChangedEvent>(HandleHudVisibilityChanged);
        EventBus.Subscribe<SceneTransitionCompletedEvent>(HandleSceneTransitionCompleted);
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        EventBus.Unsubscribe<HudVisibilityChangedEvent>(HandleHudVisibilityChanged);
        EventBus.Unsubscribe<SceneTransitionCompletedEvent>(HandleSceneTransitionCompleted);
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshHUD();
    }

    private void HandleHudVisibilityChanged(HudVisibilityChangedEvent evt)
    {
        SetHUDActive(evt.IsVisible);
    }

    private void HandleSceneTransitionCompleted(SceneTransitionCompletedEvent evt)
    {
        SetupCanvasCamera();
        SetHUDActive(evt.IsGameplayScene);
    }

    private void Start()
    {
        SetupCanvasCamera();

        if (fadeIn != null)
        {
            fadeIn.DOFade(0f, 1f);
        }
    }
}
