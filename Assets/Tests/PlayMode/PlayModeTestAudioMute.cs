#if UNITY_EDITOR
using UnityEngine;

/// <summary>
/// Mutes AudioListener output during headless Unity batchmode test runs so speaker audio
/// never plays while still keeping <see cref="AudioSource.isPlaying"/> functional.
/// </summary>
internal static class PlayModeTestAudioMute
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void MuteInBatchMode()
    {
        if (Application.isBatchMode)
        {
            AudioListener.volume = 0f;
        }
    }
}
#endif
