using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Lumenfall.Core;

namespace Lumenfall.UI.HUD
{
    /// <summary>
    /// Persistent global HUD orchestrator managing the URP Camera Stack overlay, HUD visibility across
    /// Menu and gameplay scenes, and synchronized intro playback on first gameplay entry.
    /// </summary>
    public class UIManager : PersistentSingleton<UIManager>
    {
        private const int UiLayerMaskBit = 1 << 5;

        [Header("Core References")]
        [SerializeField] private Camera hudCamera;
        [SerializeField] private HudCanvasController hudCanvasController;
        [SerializeField] private SoulOrbController soulOrbController;
        [SerializeField] private HealthHudController healthHudController;

        private HudAspectAnchor hudAspectAnchor;
        private bool hasPlayedGameplayIntro;
        private bool isHudVisible;

        protected override void Awake()
        {
            base.Awake();
            if (Instance != this) return;

            if (hudCamera != null)
            {
                hudAspectAnchor = hudCamera.GetComponent<HudAspectAnchor>();
            }
            EnsureCameraStack();
            SetHudActive(false, instant: true);
        }

        private void Start()
        {
            if (Instance != this) return;

            if (!isHudVisible && SceneTransitionManager.HasInstance)
            {
                Scene active = SceneManager.GetActiveScene();
                if (SceneTransitionManager.Instance.IsGameplayScene(active.name))
                {
                    SetHudActive(true, instant: false);
                }
            }
        }

        private void OnEnable()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EventBus.Subscribe<SceneTransitionCompletedEvent>(OnSceneTransitionCompleted);
            EventBus.Subscribe<HudVisibilityChangedEvent>(OnHudVisibilityChanged);
        }

        private void OnDisable()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            EventBus.Unsubscribe<SceneTransitionCompletedEvent>(OnSceneTransitionCompleted);
            EventBus.Unsubscribe<HudVisibilityChangedEvent>(OnHudVisibilityChanged);
        }

        private void OnSceneLoaded(Scene _, LoadSceneMode __)
        {
            EnsureCameraStack();
        }

        /// <summary>
        /// Triggers HUD slide-out or slide-in cleanly for cutscenes, menus, or pause screens.
        /// </summary>
        public void SetHudSlideVisible(bool visible, bool instant = false)
        {
            if (visible)
            {
                if (hudCamera != null) hudCamera.enabled = true;
                EnsureCameraStack();
                hudCanvasController?.ComeIn(instant);
                EventBus.Publish(new HudRefreshRequestedEvent());
            }
            else if (instant)
            {
                hudCanvasController?.GoOutInstant();
                if (hudCamera != null) hudCamera.enabled = false;
            }
            else
            {
                hudCanvasController?.GoOut();
            }

            isHudVisible = visible;
        }

        private void OnSceneTransitionCompleted(SceneTransitionCompletedEvent evt)
        {
            EnsureCameraStack();
            SetHudActive(evt.IsGameplayScene, instant: !evt.IsGameplayScene);
        }

        private void OnHudVisibilityChanged(HudVisibilityChangedEvent evt)
        {
            SetHudActive(evt.IsVisible, instant: !evt.IsVisible);
        }

        private void SetHudActive(bool visible, bool instant)
        {
            bool wasVisible = isHudVisible;
            isHudVisible = visible;

            if (!visible)
            {
                hasPlayedGameplayIntro = false;
                soulOrbController?.ResetInitialization();
                healthHudController?.ResetInitialization();

                if (hudCanvasController != null)
                {
                    if (instant) hudCanvasController.GoOutInstant();
                    else hudCanvasController.GoOut();
                }

                if (hudCamera != null) hudCamera.enabled = false;
                return;
            }

            if (hudCamera != null) hudCamera.enabled = true;
            if (hudAspectAnchor != null) hudAspectAnchor.ApplyAspect();
            EnsureCameraStack();

            if (!hasPlayedGameplayIntro)
            {
                hasPlayedGameplayIntro = true;
                hudCanvasController?.ComeIn(instant: true);
                EventBus.Publish(new HudRefreshRequestedEvent());
                soulOrbController?.PlayIntroFrame();
                healthHudController?.PlayIntroAppear();
            }
            else if (!wasVisible)
            {
                hudCanvasController?.ComeIn(instant: false);
                EventBus.Publish(new HudRefreshRequestedEvent());
            }
        }

        private void EnsureCameraStack()
        {
            if (hudCamera == null) return;

            Camera mainCam = Camera.main;
            if (mainCam == null || mainCam == hudCamera) return;

            mainCam.cullingMask &= ~UiLayerMaskBit;
            hudCamera.cullingMask = UiLayerMaskBit;

            UniversalAdditionalCameraData baseData = mainCam.GetUniversalAdditionalCameraData();
            if (baseData != null && baseData.renderType == CameraRenderType.Base)
            {
                baseData.cameraStack.RemoveAll(cam => cam == null);
                if (!baseData.cameraStack.Contains(hudCamera))
                {
                    baseData.cameraStack.Add(hudCamera);
                }
            }
        }
    }
}
