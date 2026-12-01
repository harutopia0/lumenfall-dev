using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Lumenfall.Core;

/// <summary>
/// Orchestrates additive room loading, scene transitions, screen fade overlays, and transition events via <see cref="EventBus"/>.
/// </summary>
public class SceneTransitionManager : PersistentSingleton<SceneTransitionManager>
{
    [Header("Scene Configuration")]
    [Tooltip("Scene name identifying the Main Menu / Non-gameplay screen.")]
    [SerializeField] private string menuSceneName = SceneNames.MainMenu;

    [Header("Fade Settings")]
    [SerializeField] private CanvasGroup fadeCanvasGroup;
    [SerializeField] private float fadeDuration = 0.35f;

    [Header("Spawn Settings")]
    [Tooltip("Default spawn point identifier to search for when entering a room.")]
    [SerializeField] private string defaultSpawnPointName = SceneNames.DefaultSpawnPoint;

    [Header("Startup")]
    [Tooltip("Initial room scene to load when starting from persistent core.")]
    [SerializeField] private string initialRoomScene = SceneNames.MainMenu;

    private TransitionFadeHelper fadeHelper;
    private string currentLoadedRoomScene;
    private string persistentSceneName;

    /// <summary>
    /// Initializes persistent singleton ownership and the fade helper overlay.
    /// </summary>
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
        EventBus.Subscribe<SceneTransitionEvent>(OnSceneTransitionRequested);
        EventBus.Subscribe<ScreenFadeSetEvent>(OnScreenFadeSetRequested);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<SceneTransitionEvent>(OnSceneTransitionRequested);
        EventBus.Unsubscribe<ScreenFadeSetEvent>(OnScreenFadeSetRequested);
    }

    private void OnSceneTransitionRequested(SceneTransitionEvent evt)
    {
        TransitionToScene(evt.SceneName, evt.SpawnPointName);
    }

    private void OnScreenFadeSetRequested(ScreenFadeSetEvent evt)
    {
        SetFadeAlpha(evt.Alpha, evt.BlockRaycasts);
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
            }

            EventBus.Publish(new SceneTransitionCompletedEvent(activeScene, isGameplay));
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

    /// <summary>
    /// Determines whether <paramref name="sceneName"/> matches the configured Main Menu scene.
    /// </summary>
    /// <param name="sceneName">Scene name to check.</param>
    /// <returns><c>true</c> if <paramref name="sceneName"/> matches <see cref="menuSceneName"/>.</returns>
    public bool IsMenuScene(string sceneName)
    {
        return !string.IsNullOrEmpty(sceneName) &&
               string.Equals(sceneName, menuSceneName, System.StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Determines whether <paramref name="sceneName"/> represents a playable gameplay room (neither menu nor persistent core).
    /// </summary>
    /// <param name="sceneName">Scene name to classify.</param>
    /// <returns><c>true</c> for playable room scenes; otherwise <c>false</c>.</returns>
    public bool IsGameplayScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return false;
        if (IsMenuScene(sceneName)) return false;
        if (string.Equals(sceneName, persistentSceneName, System.StringComparison.OrdinalIgnoreCase)) return false;
        return true;
    }

    /// <summary>
    /// Fades out the active room, unloads it, loads <paramref name="nextSceneName"/> additively, places the player, and fades back in.
    /// </summary>
    /// <param name="nextSceneName">Destination scene name to load.</param>
    /// <param name="targetSpawnPointName">Spawn point identifier inside <paramref name="nextSceneName"/>.</param>
    public void TransitionToScene(string nextSceneName, string targetSpawnPointName)
    {
        StartCoroutine(TransitionRoutine(nextSceneName, targetSpawnPointName));
    }

    /// <summary>
    /// Sets the persistent transition fade overlay alpha and raycast blocking immediately.
    /// </summary>
    /// <param name="alpha">Fade overlay opacity clamped to [0, 1].</param>
    /// <param name="blockRaycasts">Whether UI raycasts should be blocked while faded.</param>
    public void SetFadeAlpha(float alpha, bool blockRaycasts)
    {
        fadeHelper?.SetAlpha(alpha, blockRaycasts);
    }

    private IEnumerator LoadInitialRoomRoutine(string sceneName, string spawnPointName)
    {
        yield return LoadAdditiveAndActivate(sceneName);

        Scene loadedScene = SceneManager.GetSceneByName(sceneName);
        bool isGameplay = IsGameplayScene(sceneName);

        PlayerSpawnResolver.SetPlayerActive(isGameplay);
        if (isGameplay)
        {
            PlayerSpawnResolver.PlacePlayerInScene(spawnPointName, defaultSpawnPointName, loadedScene);
        }

        EventBus.Publish(new SceneTransitionCompletedEvent(loadedScene, isGameplay));
    }

    private IEnumerator TransitionRoutine(string nextSceneName, string targetSpawnPointName)
    {
        PlayerSpawnResolver.SetPlayerInputEnabled(false);
        fadeHelper.SetAlpha(0f, true);

        yield return StartCoroutine(fadeHelper.FadeRoutine(0f, 1f));

        if (!string.IsNullOrEmpty(currentLoadedRoomScene) && currentLoadedRoomScene != nextSceneName)
        {
            Scene oldScene = SceneManager.GetSceneByName(currentLoadedRoomScene);
            if (oldScene.IsValid() && oldScene.isLoaded)
            {
                AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(oldScene);
                while (unloadOp != null && !unloadOp.isDone) yield return null;
            }
        }

        yield return LoadAdditiveAndActivate(nextSceneName);
        currentLoadedRoomScene = nextSceneName;
        Scene newScene = SceneManager.GetSceneByName(nextSceneName);

        bool isGameplay = IsGameplayScene(nextSceneName);
        PlayerSpawnResolver.SetPlayerActive(isGameplay, enableInput: false);
        if (isGameplay)
        {
            PlayerSpawnResolver.PlacePlayerInScene(targetSpawnPointName, defaultSpawnPointName, newScene);
        }

        EventBus.Publish(new SceneTransitionCompletedEvent(newScene, isGameplay));

        yield return new WaitForEndOfFrame();
        yield return StartCoroutine(fadeHelper.FadeRoutine(1f, 0f));

        fadeHelper.SetAlpha(0f, false);
        if (isGameplay)
        {
            PlayerSpawnResolver.SetPlayerInputEnabled(true);
        }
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
