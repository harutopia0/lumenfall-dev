using System.Collections;
using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Coordinates a room's one-shot opening wake-up intro sequence and <c>F6</c> debug replay
/// by placing the player at <see cref="spawnAnchor"/>, locking them on frame 0 until gameplay input,
/// and clearing HUD/fade overlays cleanly.
/// </summary>
public class RoomIntroSequence : MonoBehaviour
{
    private const float REPLAY_FADE_DURATION = 0.35f;

    [Header("Intro Placement")]
    [Tooltip("Anchor transform where the player starts lying on the ground (defaults to Spawn_Default).")]
    [SerializeField] private Transform spawnAnchor;

    [Header("Debug Replay")]
    [Tooltip("Fades screen from black to clear before restarting the wake-up pose on F6 replay.")]
    [SerializeField] private bool fadeOnDebugReplay = true;

    private Coroutine replayRoutine;
    private bool isFadingDuringReplay;

    private void OnEnable()
    {
        EventBus.Subscribe<OpeningIntroReplayRequestedEvent>(OnReplayRequested);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<OpeningIntroReplayRequestedEvent>(OnReplayRequested);
        if (replayRoutine != null)
        {
            StopCoroutine(replayRoutine);
            replayRoutine = null;
        }

        if (isFadingDuringReplay)
        {
            isFadingDuringReplay = false;
            EventBus.Publish(new ScreenFadeSetEvent(0f, false));
        }
    }

    /// <summary>
    /// Places <paramref name="player"/> at <see cref="spawnAnchor"/> and enters <see cref="Player.wakeUpGroundState"/>
    /// frozen on frame 0 before the scene fades in.
    /// </summary>
    /// <param name="player">Active <see cref="Player"/> instance.</param>
    /// <param name="isReplay"><c>true</c> for debug <c>F6</c> replays; <c>false</c> for initial room entry.</param>
    public void PrepareBeforeFadeIn(Player player, bool isReplay)
    {
        if (player == null) return;

        if (spawnAnchor != null)
        {
            player.transform.position = spawnAnchor.position;
            if (player.rb != null)
            {
                player.rb.position = spawnAnchor.position;
                player.rb.linearVelocity = Vector2.zero;
            }
            Physics2D.SyncTransforms();
        }

        player.StartOpeningWakeUpIntro(isReplay);
    }

    /// <summary>
    /// Enables gameplay wake-up input polling after screen fade-in has completed.
    /// </summary>
    /// <param name="player">Active <see cref="Player"/> instance.</param>
    public void BeginPostFadeSequence(Player player)
    {
        if (player == null || player.wakeUpGroundState == null) return;
        player.wakeUpGroundState.BeginAcceptingWakeInput();
    }

    private void OnReplayRequested(OpeningIntroReplayRequestedEvent _)
    {
        if (!Application.isPlaying || !gameObject.activeInHierarchy) return;

        Player player = FindAnyObjectByType<Player>(FindObjectsInactive.Include);
        if (player == null) return;

        if (replayRoutine != null)
        {
            StopCoroutine(replayRoutine);
        }
        replayRoutine = StartCoroutine(ReplayIntroRoutine(player));
    }

    private IEnumerator ReplayIntroRoutine(Player player)
    {
        if (player.health != null && player.health.IsDead)
        {
            player.Revive();
        }

        EventBus.Publish(new HudVisibilityChangedEvent(false));

        if (fadeOnDebugReplay)
        {
            yield return FadeReplaySequence(player);
        }
        else
        {
            PrepareBeforeFadeIn(player, isReplay: true);
            EventBus.Publish(new CameraSnapRequestedEvent());
        }

        BeginPostFadeSequence(player);
        replayRoutine = null;
    }

    private IEnumerator FadeReplaySequence(Player player)
    {
        isFadingDuringReplay = true;
        EventBus.Publish(new ScreenFadeSetEvent(1f, true));
        PrepareBeforeFadeIn(player, isReplay: true);
        EventBus.Publish(new CameraSnapRequestedEvent());
        yield return null;

        float elapsed = 0f;
        while (elapsed < REPLAY_FADE_DURATION)
        {
            elapsed += Time.unscaledDeltaTime;
            float alpha = 1f - Mathf.Clamp01(elapsed / REPLAY_FADE_DURATION);
            EventBus.Publish(new ScreenFadeSetEvent(alpha, alpha > 0f));
            yield return null;
        }

        isFadingDuringReplay = false;
        EventBus.Publish(new ScreenFadeSetEvent(0f, false));
    }
}
