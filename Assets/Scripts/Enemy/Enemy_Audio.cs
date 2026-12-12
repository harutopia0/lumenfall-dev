using UnityEngine;
using Lumenfall.Core;

/// <summary>
/// Plays spatialized 3D combat, alert, attack, and looping locomotion SFX for an <see cref="Enemy"/>.
/// </summary>
public class Enemy_Audio : MonoBehaviour
{
    [Header("Looping Movement Source (Optional)")]
    [SerializeField] private AudioSource movementLoopSource;

    [Header("3D Sound Cues")]
    [SerializeField] private SoundCue hitCue;
    [SerializeField] private SoundCue deathCue;
    [SerializeField] private SoundCue extraDeathCue;
    [SerializeField] private SoundCue alertCue;
    [SerializeField] private SoundCue attackCue;

    private void OnDisable()
    {
        SetMovementLoop(false);
    }

    public void PlayHit() => Play3D(hitCue);

    public void PlayDeath()
    {
        SetMovementLoop(false);
        Play3D(deathCue);
        Play3D(extraDeathCue);
    }

    public void PlayAlert() => Play3D(alertCue);
    public void PlayAttack() => Play3D(attackCue);

    /// <summary>Plays an arbitrary spatialized 3D sound cue at the enemy's current position.</summary>
    public void PlayOneShotCue(SoundCue cue) => Play3D(cue);

    /// <summary>Assigns an AudioClip to the optional looping movement source and optionally starts playback.</summary>
    public void SetLoopClip(AudioClip clip, bool playNow = false)
    {
        if (movementLoopSource == null) return;
        movementLoopSource.clip = clip;
        movementLoopSource.loop = true;
        if (playNow) SetMovementLoop(true);
    }

    public void SetMovementLoop(bool active)
    {
        if (movementLoopSource == null) return;
        if (active)
        {
            if (!movementLoopSource.isPlaying && movementLoopSource.clip != null)
            {
                movementLoopSource.Play();
            }
        }
        else if (movementLoopSource.isPlaying)
        {
            movementLoopSource.Stop();
        }
    }

    private void Play3D(SoundCue cue)
    {
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.PlayAtPosition(cue, transform.position);
        }
    }
}
