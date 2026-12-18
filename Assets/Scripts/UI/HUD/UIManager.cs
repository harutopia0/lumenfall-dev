using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using Lumenfall.Core;

namespace Lumenfall.UI.HUD
{
    /// <summary>
    /// Persistent global HUD orchestrator managing the URP Camera Stack overlay, HUD visibility across
    /// Menu and gameplay scenes, and delayed intro playback gated on <see cref="IntroCompletedEvent"/>.
    /// </summary>
    public class UIManager : PersistentSingleton<UIManager>
    {
        private const int UI_LAYER_MASK_BIT = 1 << 5;

        [Header("Intro Reveal Timing")]
        [Tooltip("Delay in seconds after wake-up completes before HUD_frame begins appearing.")]
        [Min(0f)]
        [SerializeField] private float introHudAppearDelay = 0.75f;

        [Tooltip("Additional delay in seconds after HUD_frame finishes appearing before Health masks start staggered reveal.")]
        [Min(0f)]
        [SerializeField] private float maskDelayAfterFrame = 0.35f;

        [Header("Core References")]
        [SerializeField] private Camera hudCamera;
        [SerializeField] private HudCanvasController hudCanvasController;
        [FormerlySerializedAs("soulOrbController")]
        [SerializeField] private LumenOrbController lumenOrbController;
        [SerializeField] private HealthHudController healthHudController;

        private HudAspectAnchor hudAspectAnchor;
        private Camera lastStackedBaseCamera;
        private Camera[] cameraBuffer = new Camera[8];
        private bool hasCompletedIntro;
        private bool isInGameplaySession;
        private bool isHudVisible;
        private bool isSlidingOut;

        protected override void Awake()
        {
            base.Awake();
            if (instance != this) return;

            if (hudCamera != null)
            {
                hudAspectAnchor = hudCamera.GetComponent<HudAspectAnchor>();
            }
            EnsureCameraStack();
            HideAndResetHud(resetIntroState: true, instant: true);
        }

        private void Start()
        {
            if (instance != this) return;

            if (!isInGameplaySession && IsGameplaySceneName(SceneManager.GetActiveScene().name))
            {
                isInGameplaySession = true;
            }
        }

        private void OnEnable()
        {
            if (instance != this) return;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EventBus.Subscribe<SceneTransitionCompletedEvent>(OnSceneTransitionCompleted);
            EventBus.Subscribe<HudVisibilityChangedEvent>(OnHudVisibilityChanged);
            EventBus.Subscribe<IntroCompletedEvent>(OnIntroCompleted);
        }

        private void OnDisable()
        {
            if (instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            EventBus.Unsubscribe<SceneTransitionCompletedEvent>(OnSceneTransitionCompleted);
            EventBus.Unsubscribe<HudVisibilityChangedEvent>(OnHudVisibilityChanged);
            EventBus.Unsubscribe<IntroCompletedEvent>(OnIntroCompleted);
        }

        /// <inheritdoc/>
        protected override void OnDestroy()
        {
            if (instance == this)
            {
                UnstackPreviousBaseCamera(null);
                lastStackedBaseCamera = null;
            }
            base.OnDestroy();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single)
            {
                isInGameplaySession = IsGameplaySceneName(scene.name);
            }
            EnsureCameraStack();
        }

        /// <summary>
        /// Triggers HUD slide-out or slide-in cleanly for cutscenes, menus, or pause screens.
        /// </summary>
        /// <param name="visible"><c>true</c> to reveal the HUD (when intro has completed); <c>false</c> to slide out.</param>
        /// <param name="instant"><c>true</c> to skip the 0.15s scale/slide animation.</param>
        public void SetHudSlideVisible(bool visible, bool instant = false)
        {
            if (visible)
            {
                if (!hasCompletedIntro) return;
                ShowSteadyHud(instant);
                return;
            }

            HideAndResetHud(resetIntroState: false, instant: instant);
        }

        private void OnSceneTransitionCompleted(SceneTransitionCompletedEvent evt)
        {
            EnsureCameraStack();
            isInGameplaySession = evt.IsGameplayScene;

            if (!evt.IsGameplayScene || !hasCompletedIntro)
            {
                HideAndResetHud(resetIntroState: true, instant: true);
                return;
            }

            ShowSteadyHud(instant: false);
        }

        private void OnHudVisibilityChanged(HudVisibilityChangedEvent evt)
        {
            if (!evt.IsVisible)
            {
                bool isMenu = !IsGameplaySessionActive();
                HideAndResetHud(resetIntroState: isMenu, instant: true);
                return;
            }

            if (!hasCompletedIntro) return;
            ShowSteadyHud(instant: false);
        }

        private void OnIntroCompleted(IntroCompletedEvent evt)
        {
            if (!IsGameplaySessionActive()) return;
            if (hasCompletedIntro && !evt.ReplayIfAlreadyPlayed) return;

            StartGameplayHudIntro();
        }

        private void StartGameplayHudIntro()
        {
            hasCompletedIntro = true;
            isHudVisible = true;
            isSlidingOut = false;

            if (hudCamera != null) hudCamera.enabled = true;
            if (hudAspectAnchor != null) hudAspectAnchor.ApplyAspect();
            EnsureCameraStack();

            // Activate HUD canvas first so child Awake/OnEnable complete before hiding visuals for intro refresh.
            hudCanvasController?.ComeIn(instant: true);
            lumenOrbController?.PrepareForIntro();
            healthHudController?.PrepareForIntro();

            EventBus.Publish(new HudRefreshRequestedEvent());

            if (lumenOrbController != null)
            {
                lumenOrbController.PlayIntroFrame(introHudAppearDelay, OnIntroFrameCompleted);
            }
            else
            {
                OnIntroFrameCompleted();
            }
        }

        private void OnIntroFrameCompleted()
        {
            if (!isHudVisible || !IsGameplaySessionActive()) return;
            healthHudController?.PlayIntroAppear(maskDelayAfterFrame);
        }

        private void ShowSteadyHud(bool instant)
        {
            bool wasVisible = isHudVisible;
            isHudVisible = true;
            isSlidingOut = false;

            if (hudCamera != null) hudCamera.enabled = true;
            if (hudAspectAnchor != null) hudAspectAnchor.ApplyAspect();
            EnsureCameraStack();

            if (!wasVisible)
            {
                hudCanvasController?.ComeIn(instant);
                lumenOrbController?.PrepareForSteadyResync();
                healthHudController?.PrepareForSteadyResync();
                EventBus.Publish(new HudRefreshRequestedEvent());
            }
            else if (instant)
            {
                hudCanvasController?.ComeIn(true);
            }
        }

        private void HideAndResetHud(bool resetIntroState, bool instant)
        {
            if (ShouldSkipHide(resetIntroState, instant)) return;

            isHudVisible = false;

            if (resetIntroState)
            {
                hasCompletedIntro = false;
                lumenOrbController?.ResetInitialization();
                healthHudController?.ResetInitialization();
            }

            if (instant || hudCanvasController == null)
            {
                isSlidingOut = false;
                hudCanvasController?.GoOutInstant();
                DisableHudCameraIfHidden();
                return;
            }

            isSlidingOut = true;
            hudCanvasController.GoOut(DisableHudCameraIfHidden);
        }

        private bool ShouldSkipHide(bool resetIntroState, bool instant)
        {
            if (resetIntroState || isHudVisible) return false;
            bool cameraEnabled = hudCamera != null && hudCamera.enabled;
            return !cameraEnabled || (!instant && isSlidingOut);
        }

        private void DisableHudCameraIfHidden()
        {
            isSlidingOut = false;
            if (!isHudVisible && hudCamera != null)
            {
                hudCamera.enabled = false;
            }
        }

        private bool IsGameplaySessionActive()
        {
            return isInGameplaySession || IsGameplaySceneName(SceneManager.GetActiveScene().name);
        }

        private static bool IsGameplaySceneName(string sceneName)
        {
            if (SceneTransitionManager.HasInstance)
            {
                return SceneTransitionManager.Instance.IsGameplayScene(sceneName);
            }

            return !string.Equals(sceneName, SceneNames.MainMenu, System.StringComparison.OrdinalIgnoreCase)
                && !string.Equals(sceneName, SceneNames.PersistentCore, System.StringComparison.OrdinalIgnoreCase);
        }

        private void EnsureCameraStack()
        {
            if (hudCamera == null) return;

            ConfigureOverlayCamera();

            Camera mainCam = Camera.main;
            CleanupBaseCameras(mainCam);
            AttachToBaseCamera(mainCam);
        }

        private void ConfigureOverlayCamera()
        {
            hudCamera.cullingMask = UI_LAYER_MASK_BIT;
            UniversalAdditionalCameraData hudData = hudCamera.GetUniversalAdditionalCameraData();
            if (hudData == null) return;

            hudData.renderType = CameraRenderType.Overlay;
            hudData.renderPostProcessing = false;
        }

        private void CleanupBaseCameras(Camera activeMainCam)
        {
            int count = Camera.allCamerasCount;
            if (count > cameraBuffer.Length)
            {
                cameraBuffer = new Camera[count];
            }

            int retrieved = Camera.GetAllCameras(cameraBuffer);
            for (int i = 0; i < retrieved; i++)
            {
                StripUiLayerFromBaseCamera(cameraBuffer[i], activeMainCam);
                cameraBuffer[i] = null;
            }
        }

        private void StripUiLayerFromBaseCamera(Camera cam, Camera activeMainCam)
        {
            if (cam == null || cam == hudCamera) return;

            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            if (data == null || data.renderType != CameraRenderType.Base) return;

            cam.cullingMask &= ~UI_LAYER_MASK_BIT;
            if (cam != activeMainCam)
            {
                data.cameraStack.Remove(hudCamera);
            }
        }

        private void AttachToBaseCamera(Camera mainCam)
        {
            UnstackPreviousBaseCamera(mainCam);

            if (mainCam == null || mainCam == hudCamera)
            {
                lastStackedBaseCamera = null;
                return;
            }

            UniversalAdditionalCameraData baseData = mainCam.GetUniversalAdditionalCameraData();
            if (baseData != null && baseData.renderType == CameraRenderType.Base)
            {
                baseData.cameraStack.RemoveAll(cam => cam == null);
                if (!baseData.cameraStack.Contains(hudCamera))
                {
                    baseData.cameraStack.Add(hudCamera);
                }
                lastStackedBaseCamera = mainCam;
                return;
            }

            lastStackedBaseCamera = null;
        }

        private void UnstackPreviousBaseCamera(Camera nextMainCam)
        {
            if (lastStackedBaseCamera == null || lastStackedBaseCamera == nextMainCam) return;

            UniversalAdditionalCameraData oldData = lastStackedBaseCamera.GetUniversalAdditionalCameraData();
            if (oldData != null)
            {
                oldData.cameraStack.Remove(hudCamera);
            }
        }
    }
}
