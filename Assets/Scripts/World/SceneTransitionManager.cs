using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Lumenfall.Core;

/// <summary>
/// Orchestrates additive room loading (<see cref="SceneLoad"/>), cross-scene transitions,
/// death respawn reloads, MapZone asset cleanup, and screen fade overlays via <see cref="EventBus"/>.
/// </summary>
public class SceneTransitionManager : PersistentSingleton<SceneTransitionManager>
{
    private const float DeathFadeOutDuration = 0.8f;
    private const float FadeInFailSafeSeconds = 5.0f;

    [Header("Scene Configuration")]
    [Tooltip("Scene name identifying the Main Menu / Non-gameplay screen.")]
    [SerializeField] private string menuSceneName = SceneNames.MainMenu;

    [Header("Fade Settings")]
    [SerializeField] private CanvasGroup fadeCanvasGroup;
    [SerializeField] private float fadeDuration = 0.5f;
    [SerializeField] private float fadeInDuration = 0.4f;

    [Header("Spawn Settings")]
    [Tooltip("Default spawn point identifier to search for when entering a room.")]
    [SerializeField] private string defaultSpawnPointName = SceneNames.DefaultSpawnPoint;

    [Header("Startup")]
    [Tooltip("Initial room scene to load when starting from persistent core.")]
    [SerializeField] private string initialRoomScene = SceneNames.MainMenu;

    private TransitionFadeHelper fadeHelper;
    private string currentLoadedRoomScene;
    private string persistentSceneName;
    private bool hasPlayedOpeningIntro;
    private Coroutine activeTransitionRoutine;
    private Coroutine activeIntroFadeRoutine;
    private Coroutine activeFadeFailSafeRoutine;

    public bool IsTransitioning => activeTransitionRoutine != null;
    public string CurrentLoadedRoomScene => currentLoadedRoomScene;

    protected override void Awake()
    {
        persistentSceneName = gameObject.scene.name;
        base.Awake();
        if (instance != this) return;

        fadeHelper = new TransitionFadeHelper(fadeCanvasGroup, fadeDuration);
        fadeHelper.SetAlpha(0f, false);
    }

    private void OnEnable()
    {
        if (instance != this) return;
        EventBus.Subscribe<SceneTransitionEvent>(OnSceneTransitionRequested);
        EventBus.Subscribe<ScreenFadeSetEvent>(OnScreenFadeSetRequested);
        EventBus.Subscribe<PlayerDeathRespawnRequestedEvent>(OnPlayerDeathRespawnRequested);
    }

    private void OnDisable()
    {
        if (instance != this) return;
        EventBus.Unsubscribe<SceneTransitionEvent>(OnSceneTransitionRequested);
        EventBus.Unsubscribe<ScreenFadeSetEvent>(OnScreenFadeSetRequested);
        EventBus.Unsubscribe<PlayerDeathRespawnRequestedEvent>(OnPlayerDeathRespawnRequested);
        StopActiveIntroFade();
        StopFadeFailSafe();
    }

    private void OnSceneTransitionRequested(SceneTransitionEvent evt)
    {
        if (string.IsNullOrEmpty(evt.SceneName)) return;
        if (activeTransitionRoutine != null) return;
        StopActiveIntroFade();
        activeTransitionRoutine = StartCoroutine(BeginSceneTransitionRoutine(evt));
    }

    private void OnScreenFadeSetRequested(ScreenFadeSetEvent evt)
    {
        StopActiveIntroFade();
        SetFadeAlpha(evt.Alpha, evt.BlockRaycasts);
    }

    private void OnPlayerDeathRespawnRequested(PlayerDeathRespawnRequestedEvent _)
    {
        if (activeTransitionRoutine != null) return;
        StopActiveIntroFade();
        activeTransitionRoutine = StartCoroutine(DeathRespawnRoutine());
    }

    private void Start()
    {
        Scene activeScene = SceneManager.GetActiveScene();

        if (activeScene.name != persistentSceneName)
        {
            currentLoadedRoomScene = activeScene.name;
            bool isGameplay = IsGameplayScene(activeScene.name);

            PlayerSpawnResolver.SetPlayerActive(isGameplay);
            if (isGameplay)
            {
                PlayerSpawnResolver.PlacePlayerInScene(defaultSpawnPointName, defaultSpawnPointName, activeScene);
                CameraController cam = FindAnyObjectByType<CameraController>(FindObjectsInactive.Include);
                cam?.PositionToHero(forceDirect: false);
            }

            EventBus.Publish(new SceneTransitionCompletedEvent(activeScene, isGameplay));
            if (isGameplay && TryPrepareRoomIntro(activeScene, out RoomIntroSequence intro, out Player introPlayer))
            {
                activeIntroFadeRoutine = StartCoroutine(DirectPlayIntroFadeRoutine(intro, introPlayer));
            }
            else if (isGameplay)
            {
                EventBus.Publish(new RoomFinishedEnteringEvent(activeScene, activeScene.name));
            }
        }
        else if (!string.IsNullOrEmpty(initialRoomScene))
        {
            currentLoadedRoomScene = initialRoomScene;
            if (IsMenuScene(initialRoomScene))
            {
                PlayerSpawnResolver.SetPlayerActive(false);
                EventBus.Publish(new HudVisibilityChangedEvent(false));
            }
            StartCoroutine(LoadInitialRoomRoutine(initialRoomScene, defaultSpawnPointName));
        }
    }

    public bool IsMenuScene(string sceneName)
    {
        return !string.IsNullOrEmpty(sceneName) &&
               string.Equals(sceneName, menuSceneName, System.StringComparison.OrdinalIgnoreCase);
    }

    public bool IsGameplayScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return false;
        if (IsMenuScene(sceneName)) return false;
        if (string.Equals(sceneName, persistentSceneName, System.StringComparison.OrdinalIgnoreCase)) return false;
        return true;
    }

    public void TransitionToScene(string nextSceneName, string targetSpawnPointName)
    {
        OnSceneTransitionRequested(new SceneTransitionEvent(nextSceneName, targetSpawnPointName));
    }

    public void SetFadeAlpha(float alpha, bool blockRaycasts)
    {
        fadeHelper?.SetAlpha(alpha, blockRaycasts);
    }

    /// <summary>
    /// Stops any active transition/fade coroutines and resets transition state (used for test isolation).
    /// </summary>
    public void ResetTransitionState(float? fadeDurationOverride = null, bool? skipOpeningIntro = null)
    {
        StopAllCoroutines();
        activeTransitionRoutine = null;
        activeIntroFadeRoutine = null;
        activeFadeFailSafeRoutine = null;
        currentLoadedRoomScene = null;

        if (skipOpeningIntro.HasValue)
        {
            hasPlayedOpeningIntro = skipOpeningIntro.Value;
        }

        if (fadeDurationOverride.HasValue)
        {
            fadeDuration = fadeDurationOverride.Value;
            fadeInDuration = fadeDurationOverride.Value;
            fadeHelper = new TransitionFadeHelper(fadeCanvasGroup, fadeDuration);
        }

        fadeHelper?.SetAlpha(0f, false);
    }

    /// <summary>
    /// Resets session persistence, pool instances, and player state when returning to the Main Menu.
    /// </summary>
    public void ReturnToMainMenuReset()
    {
        hasPlayedOpeningIntro = false;
        SceneData.Instance.Reset();
        PoolManager.Instance?.RecycleAllActive();

        Player player = FindAnyObjectByType<Player>(FindObjectsInactive.Include);
        player?.ResetSessionState();
        PlayerSpawnResolver.SetPlayerActive(false);
        EventBus.Publish(new HudVisibilityChangedEvent(false));
    }

    private IEnumerator LoadInitialRoomRoutine(string sceneName, string spawnPointName)
    {
        DeactivateAllRoomScenes(excludeSceneName: sceneName);
        yield return LoadAdditiveAndActivate(sceneName);

        Scene loadedScene = SceneManager.GetSceneByName(sceneName);
        bool isGameplay = IsGameplayScene(sceneName);

        PlayerSpawnResolver.SetPlayerActive(isGameplay);
        if (isGameplay)
        {
            PlayerSpawnResolver.PlacePlayerInScene(spawnPointName, defaultSpawnPointName, loadedScene);
            CameraController cam = FindAnyObjectByType<CameraController>(FindObjectsInactive.Include);
            cam?.PositionToHero(forceDirect: false);
        }

        EventBus.Publish(new SceneTransitionCompletedEvent(loadedScene, isGameplay));
        if (isGameplay && TryPrepareRoomIntro(loadedScene, out RoomIntroSequence intro, out Player introPlayer))
        {
            activeIntroFadeRoutine = StartCoroutine(DirectPlayIntroFadeRoutine(intro, introPlayer));
        }
        else if (isGameplay)
        {
            EventBus.Publish(new RoomFinishedEnteringEvent(loadedScene, loadedScene.name));
        }
    }

    private IEnumerator BeginSceneTransitionRoutine(SceneTransitionEvent evt)
    {
        string sourceSceneName = currentLoadedRoomScene;
        Scene previousScene = !string.IsNullOrEmpty(sourceSceneName)
            ? SceneManager.GetSceneByName(sourceSceneName)
            : default;
        MapZone previousZone = GetSceneMapZone(sourceSceneName);

        if (IsGameplayScene(sourceSceneName))
        {
            EventBus.Publish(new SaveLevelStateRequestedEvent());
        }

        Player player = FindAnyObjectByType<Player>(FindObjectsInactive.Include);
        if (player != null && IsGameplayScene(sourceSceneName))
        {
            player.LeaveScene(evt.LeaveDirection);
        }
        else
        {
            player?.DetachFromPlatform();
            PlayerSpawnResolver.SetPlayerInputEnabled(false);
        }

        CameraController cameraController = FindAnyObjectByType<CameraController>(FindObjectsInactive.Include);
        if (!evt.PreventCameraFadeOut)
        {
            cameraController?.FreezeInPlace(freezeTargetAlso: true);
        }

        bool activationAllowed = false;
        SceneLoad sceneLoad = new SceneLoad(evt.SceneName)
        {
            IsActivationAllowed = () => activationAllowed
        };
        StartCoroutine(sceneLoad.BeginRoutine());

        if (!evt.PreventCameraFadeOut)
        {
            fadeHelper.SetAlpha(0f, true);
            yield return StartCoroutine(fadeHelper.FadeRoutine(0f, 1f));
        }

        while (sceneLoad.Phase < SceneLoad.Phases.FetchComplete && !sceneLoad.IsFinished)
        {
            yield return null;
        }

        PoolManager.Instance?.RecycleAllActive();
        cameraController?.ClearAreasOnUnload();
        DeactivateAllRoomScenes();
        if (previousScene.IsValid() && previousScene.isLoaded &&
            string.Equals(sourceSceneName, evt.SceneName, StringComparison.OrdinalIgnoreCase))
        {
            AsyncOperation sameSceneUnload = SceneManager.UnloadSceneAsync(previousScene);
            while (sameSceneUnload != null && !sameSceneUnload.isDone) yield return null;
        }

        activationAllowed = true;
        while (!sceneLoad.IsFinished)
        {
            yield return null;
        }

        Scene newScene = SceneManager.GetSceneByName(evt.SceneName);
        if (newScene.IsValid() && newScene.isLoaded)
        {
            SceneManager.SetActiveScene(newScene);
        }

        yield return UnloadPreviousRoomIfNeeded(evt.SceneName, allowSameSceneUnload: false);
        currentLoadedRoomScene = evt.SceneName;

        MapZone nextZone = GetSceneMapZone(evt.SceneName);
        if (evt.AlwaysUnloadUnusedAssets ||
            (previousZone != MapZone.None && nextZone != MapZone.None && previousZone != nextZone))
        {
            yield return Resources.UnloadUnusedAssets();
            GC.Collect();
        }

        if (evt.AtmosSnapshot != null) evt.AtmosSnapshot.TransitionTo(0.5f);
        if (evt.MusicSnapshot != null) evt.MusicSnapshot.TransitionTo(0.5f);

        bool isGameplay = IsGameplayScene(evt.SceneName);
        if (!isGameplay)
        {
            ReturnToMainMenuReset();
            EventBus.Publish(new SceneTransitionCompletedEvent(newScene, false));
            yield return new WaitForEndOfFrame();
            yield return StartCoroutine(fadeHelper.FadeRoutine(1f, 0f));
            fadeHelper.SetAlpha(0f, false);
            activeTransitionRoutine = null;
            yield break;
        }

        PlayerSpawnResolver.SetPlayerActive(true, enableInput: false);
        player = FindAnyObjectByType<Player>(FindObjectsInactive.Include);

        bool isOpeningSpawn = string.IsNullOrEmpty(evt.SpawnPointName) ||
                              evt.SpawnPointName.IndexOf("Spawn_Default", StringComparison.OrdinalIgnoreCase) >= 0;

        if (isOpeningSpawn && HasUnplayedRoomIntro(newScene))
        {
            PlayerSpawnResolver.PlacePlayerInScene(evt.SpawnPointName, defaultSpawnPointName, newScene);
            TryPrepareRoomIntro(newScene, out RoomIntroSequence intro, out Player introPlayer);
            cameraController?.PositionToHero(forceDirect: false);
            EventBus.Publish(new SceneTransitionCompletedEvent(newScene, true));
            yield return new WaitForSeconds(Player_SceneTransitionState.PreFadeWait);
            yield return StartCoroutine(fadeHelper.FadeRoutine(1f, 0f, fadeInDuration));
            fadeHelper.SetAlpha(0f, false);
            intro.BeginPostFadeSequence(introPlayer);
            EventBus.Publish(new RoomFinishedEnteringEvent(newScene, newScene.name));
            activeTransitionRoutine = null;
            yield break;
        }

        TransitionPoint enterGate = PlayerSpawnResolver.FindTransitionPointInScene(newScene, evt.SpawnPointName);
        if (player != null && enterGate != null)
        {
            player.PrepareEnterScene(enterGate);
            Vector2 areaProbePos = ResolveCameraEntryProbePosition(enterGate, player.transform.position);

            if (cameraController != null)
            {
                cameraController.InitializeAreasForScene(newScene, areaProbePos, snap: false);
            }
            else
            {
                EventBus.Publish(new CameraInitializeSceneAreasEvent(newScene, areaProbePos));
            }

            GatePosition enterPos = enterGate.GetGatePosition();
            bool forceDirect = enterPos == GatePosition.Left || enterPos == GatePosition.Right;
            cameraController?.PositionToHero(forceDirect);

            EventBus.Publish(new SceneTransitionCompletedEvent(newScene, true));

            StartFadeFailSafe();
            EntityState nextState = player.idleState;
            bool keepCurrentState = false;

            yield return StartCoroutine(player.sceneTransitionState.ExecuteEnterRoutine(
                enterGate,
                evt.EntryDelay,
                () =>
                {
                    cameraController?.ClearStartLockTimer();
                    if (!evt.PreventCameraFadeOut)
                    {
                        StartCoroutine(RunFadeInTrackRoutine());
                    }
                    else
                    {
                        StopFadeFailSafe();
                        fadeHelper.SetAlpha(0f, false);
                    }
                },
                (resolvedState, keepState) =>
                {
                    nextState = resolvedState;
                    keepCurrentState = keepState;
                }));

            Vector3? gateRespawn = (!enterGate.nonHazardGate && enterGate.respawnMarker != null)
                ? enterGate.respawnMarker.position
                : (Vector3?)null;
            player.FinishedEnteringScene(
                nextState,
                setHazardRespawn: true,
                hazardRespawnOverride: gateRespawn,
                keepCurrentState: keepCurrentState);
            EventBus.Publish(new RoomFinishedEnteringEvent(newScene, newScene.name));
        }
        else
        {
            PlayerSpawnResolver.PlacePlayerInScene(evt.SpawnPointName, defaultSpawnPointName, newScene);
            cameraController?.PositionToHero(forceDirect: false);
            EventBus.Publish(new SceneTransitionCompletedEvent(newScene, true));

            yield return new WaitForSeconds(Player_SceneTransitionState.PreFadeWait);
            if (!evt.PreventCameraFadeOut)
            {
                yield return StartCoroutine(fadeHelper.FadeRoutine(1f, 0f, fadeInDuration));
            }
            fadeHelper.SetAlpha(0f, false);
            PlayerSpawnResolver.SetPlayerInputEnabled(true);
            EventBus.Publish(new RoomFinishedEnteringEvent(newScene, newScene.name));
        }

        activeTransitionRoutine = null;
    }

    private IEnumerator DeathRespawnRoutine()
    {
        SceneData.Instance.ResetSemiPersistentItems();
        EventBus.Publish(new ResetSemiPersistentRequestedEvent());

        CameraController cameraController = FindAnyObjectByType<CameraController>(FindObjectsInactive.Include);
        cameraController?.FreezeInPlace(freezeTargetAlso: true);

        fadeHelper.SetAlpha(0f, true);
        yield return StartCoroutine(fadeHelper.FadeRoutine(0f, 1f, DeathFadeOutDuration));

        PoolManager.Instance?.RecycleAllActive();
        cameraController?.ClearAreasOnUnload();
        Player activePlayer = FindAnyObjectByType<Player>(FindObjectsInactive.Include);
        activePlayer?.DetachFromPlatform();
        DeactivateAllRoomScenes();

        string targetRespawnScene = string.IsNullOrEmpty(SceneData.Instance.RespawnScene)
            ? SceneNames.DefaultRoom
            : SceneData.Instance.RespawnScene;

        yield return UnloadPreviousRoomIfNeeded(targetRespawnScene, allowSameSceneUnload: true);
        yield return LoadAdditiveAndActivate(targetRespawnScene);

        currentLoadedRoomScene = targetRespawnScene;
        Scene newScene = SceneManager.GetSceneByName(targetRespawnScene);

        Player player = FindAnyObjectByType<Player>(FindObjectsInactive.Include);
        if (player != null)
        {
            player.gameObject.SetActive(true);
            player.Revive();

            if (SceneData.Instance.RespawnType == 1)
            {
                RestBench bench = PlayerSpawnResolver.FindRestBenchInScene(newScene, SceneData.Instance.RespawnMarkerName);
                if (bench != null)
                {
                    bench.BeginRespawnAtBench(player);
                    player.SetHazardRespawn(bench.GetSitPosition(player));
                }
                else
                {
                    PlayerSpawnResolver.PlacePlayerInScene(SceneData.Instance.RespawnMarkerName, defaultSpawnPointName, newScene);
                }
            }
            else
            {
                PlayerSpawnResolver.PlacePlayerInScene(SceneData.Instance.RespawnMarkerName, defaultSpawnPointName, newScene);
            }

            if (cameraController != null)
            {
                cameraController.InitializeAreasForScene(newScene, player.transform.position, snap: false);
                cameraController.PositionToHero(forceDirect: false);
            }
            else
            {
                EventBus.Publish(new CameraInitializeSceneAreasEvent(newScene, player.transform.position));
            }
        }

        EventBus.Publish(new SceneTransitionCompletedEvent(newScene, true));

        yield return new WaitForSeconds(Player_SceneTransitionState.PreFadeWait);
        yield return StartCoroutine(fadeHelper.FadeRoutine(1f, 0f));
        fadeHelper.SetAlpha(0f, false);
        EventBus.Publish(new RoomFinishedEnteringEvent(newScene, newScene.name));

        activeTransitionRoutine = null;
    }

    /// <summary>
    /// Resolves an interior probe position inside the destination room so room-edge <see cref="CameraLockArea"/>
    /// sub-zones lock before fade-in even when the hero spawns outside the gate collider.
    /// </summary>
    public static Vector2 ResolveCameraEntryProbePosition(TransitionPoint enterGate, Vector2 playerPos)
    {
        if (enterGate == null) return playerPos;

        GatePosition gatePos = enterGate.GetGatePosition();
        switch (gatePos)
        {
            case GatePosition.Left:
                if (enterGate.TryGetComponent<Collider2D>(out Collider2D leftCol))
                {
                    return new Vector2(Mathf.Max(playerPos.x, leftCol.bounds.max.x + 1.5f), playerPos.y);
                }
                return new Vector2(enterGate.transform.position.x + enterGate.entryOffset.x + 2.5f, playerPos.y);

            case GatePosition.Right:
                if (enterGate.TryGetComponent<Collider2D>(out Collider2D rightCol))
                {
                    return new Vector2(Mathf.Min(playerPos.x, rightCol.bounds.min.x - 1.5f), playerPos.y);
                }
                return new Vector2(enterGate.transform.position.x + enterGate.entryOffset.x - 2.5f, playerPos.y);

            case GatePosition.Top:
                return new Vector2(playerPos.x, playerPos.y - 2.5f);

            case GatePosition.Bottom:
            case GatePosition.Door:
            default:
                return playerPos;
        }
    }

    private IEnumerator RunFadeInTrackRoutine()
    {
        yield return StartCoroutine(fadeHelper.FadeRoutine(1f, 0f, fadeInDuration));
        StopFadeFailSafe();
        fadeHelper.SetAlpha(0f, false);
    }

    private void StartFadeFailSafe()
    {
        StopFadeFailSafe();
        activeFadeFailSafeRoutine = StartCoroutine(FadeInFailSafeRoutine());
    }

    private void StopFadeFailSafe()
    {
        if (activeFadeFailSafeRoutine == null) return;
        StopCoroutine(activeFadeFailSafeRoutine);
        activeFadeFailSafeRoutine = null;
    }

    private IEnumerator FadeInFailSafeRoutine()
    {
        yield return new WaitForSecondsRealtime(FadeInFailSafeSeconds);
        fadeHelper?.SetAlpha(0f, false);
        activeFadeFailSafeRoutine = null;
    }

    private void DeactivateAllRoomScenes(string excludeSceneName = null)
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (!scene.IsValid() || !scene.isLoaded) continue;
            if (string.Equals(scene.name, persistentSceneName, StringComparison.OrdinalIgnoreCase)) continue;
            if (string.Equals(scene.name, "DontDestroyOnLoad", StringComparison.OrdinalIgnoreCase)) continue;
            if (scene.name.StartsWith("InitTestScene", StringComparison.OrdinalIgnoreCase)) continue;
            if (!string.IsNullOrEmpty(excludeSceneName) &&
                string.Equals(scene.name, excludeSceneName, StringComparison.OrdinalIgnoreCase)) continue;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root == null || !root.activeSelf) continue;
                if (root.name.IndexOf("tests runner", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                root.SetActive(false);
            }
        }

        Physics2D.SyncTransforms();
    }

    private void DeactivateSceneRoots(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return;
        if (string.Equals(sceneName, persistentSceneName, StringComparison.OrdinalIgnoreCase)) return;

        Scene scene = SceneManager.GetSceneByName(sceneName);
        if (!scene.IsValid() || !scene.isLoaded) return;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root != null && root.activeSelf)
            {
                root.SetActive(false);
            }
        }

        Physics2D.SyncTransforms();
    }

    private IEnumerator UnloadPreviousRoomIfNeeded(string nextSceneName, bool allowSameSceneUnload)
    {
        if (string.IsNullOrEmpty(currentLoadedRoomScene)) yield break;
        if (!allowSameSceneUnload && currentLoadedRoomScene == nextSceneName) yield break;

        Scene oldScene = SceneManager.GetSceneByName(currentLoadedRoomScene);
        if (!oldScene.IsValid() || !oldScene.isLoaded) yield break;

        AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(oldScene);
        while (unloadOp != null && !unloadOp.isDone) yield return null;
    }

    private static MapZone GetSceneMapZone(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return MapZone.None;
        Scene scene = SceneManager.GetSceneByName(sceneName);
        if (!scene.IsValid() || !scene.isLoaded) return MapZone.None;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            RoomSceneSettings settings = root.GetComponentInChildren<RoomSceneSettings>(true);
            if (settings != null) return settings.mapZone;
        }

        return MapZone.None;
    }

    private void StopActiveIntroFade()
    {
        if (activeIntroFadeRoutine == null) return;
        StopCoroutine(activeIntroFadeRoutine);
        activeIntroFadeRoutine = null;
    }

    private bool HasUnplayedRoomIntro(Scene targetScene)
    {
        if (hasPlayedOpeningIntro || !targetScene.IsValid() || !targetScene.isLoaded) return false;
        foreach (GameObject root in targetScene.GetRootGameObjects())
        {
            if (root.GetComponentInChildren<RoomIntroSequence>(true) != null) return true;
        }
        return false;
    }

    private bool TryPrepareRoomIntro(Scene targetScene, out RoomIntroSequence introSequence, out Player player)
    {
        introSequence = null;
        player = null;
        if (hasPlayedOpeningIntro || !targetScene.IsValid() || !targetScene.isLoaded) return false;

        foreach (GameObject root in targetScene.GetRootGameObjects())
        {
            introSequence = root.GetComponentInChildren<RoomIntroSequence>(true);
            if (introSequence != null) break;
        }

        if (introSequence == null) return false;

        player = FindAnyObjectByType<Player>(FindObjectsInactive.Include);
        if (player == null) return false;

        hasPlayedOpeningIntro = true;
        introSequence.PrepareBeforeFadeIn(player, isReplay: false);
        return true;
    }

    private IEnumerator DirectPlayIntroFadeRoutine(RoomIntroSequence intro, Player introPlayer)
    {
        fadeHelper?.SetAlpha(1f, true);
        yield return null;
        if (fadeHelper != null)
        {
            yield return StartCoroutine(fadeHelper.FadeRoutine(1f, 0f));
            fadeHelper.SetAlpha(0f, false);
        }
        intro?.BeginPostFadeSequence(introPlayer);
        activeIntroFadeRoutine = null;
    }

    private static IEnumerator LoadAdditiveAndActivate(string sceneName)
    {
        AsyncOperation loadOp = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        while (loadOp != null && !loadOp.isDone) yield return null;

        Scene loadedScene = SceneManager.GetSceneByName(sceneName);
        if (loadedScene.IsValid() && loadedScene.isLoaded)
        {
            SceneManager.SetActiveScene(loadedScene);
        }
    }
}
