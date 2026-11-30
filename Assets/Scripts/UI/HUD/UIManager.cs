using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DG.Tweening;
using Lumenfall.Core;

public class UIManager : PersistentSingleton<UIManager>
{
    [SerializeField] private Image fadeIn;

    protected override void Awake()
    {
        base.Awake();
        if (instance != this) return;

        SetupCanvasCamera();
    }

    public void SetupCanvasCamera()
    {
        Camera targetCamera = CameraController.HasInstance ? CameraController.Instance.Cam : null;
        if (targetCamera == null) targetCamera = Camera.main;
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

    public void RefreshHUD()
    {
        SetupCanvasCamera();
        EventBus.Publish(new HudRefreshRequestedEvent());
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
        EventBus.Subscribe<SceneTransitionCompletedEvent>(HandleSceneTransitionCompleted);
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        EventBus.Unsubscribe<SceneTransitionCompletedEvent>(HandleSceneTransitionCompleted);
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshHUD();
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

        if (SceneTransitionManager.HasInstance &&
            SceneTransitionManager.Instance.IsGameplayScene(SceneManager.GetActiveScene().name))
        {
            SetHUDActive(true);
        }
    }
}
