using System.Collections;
using UnityEngine;

/// <summary>
/// Controls screen fade overlay alpha and unscaled transition fade coroutines for <see cref="SceneTransitionManager"/>.
/// </summary>
public class TransitionFadeHelper
{
    private readonly CanvasGroup fadeCanvasGroup;
    private readonly float fadeDuration;

    /// <summary>
    /// Initializes a fade helper bound to a persistent <see cref="CanvasGroup"/>.
    /// </summary>
    /// <param name="fadeCanvasGroup">Target overlay CanvasGroup.</param>
    /// <param name="fadeDuration">Default fade transition duration in seconds.</param>
    public TransitionFadeHelper(CanvasGroup fadeCanvasGroup, float fadeDuration)
    {
        this.fadeCanvasGroup = fadeCanvasGroup;
        this.fadeDuration = fadeDuration;
    }

    /// <summary>
    /// Sets fade overlay opacity and raycast blocking immediately.
    /// </summary>
    /// <param name="alpha">Normalized alpha value in [0, 1].</param>
    /// <param name="blockRaycasts">Whether pointer raycasts should be intercepted by the overlay.</param>
    public void SetAlpha(float alpha, bool blockRaycasts)
    {
        if (fadeCanvasGroup == null) return;

        fadeCanvasGroup.alpha = Mathf.Clamp01(alpha);
        fadeCanvasGroup.blocksRaycasts = blockRaycasts;
    }

    /// <summary>
    /// Interpolates fade overlay opacity from <paramref name="fromAlpha"/> to <paramref name="toAlpha"/> using unscaled time.
    /// </summary>
    public IEnumerator FadeRoutine(float fromAlpha, float toAlpha)
    {
        yield return FadeRoutine(fromAlpha, toAlpha, fadeDuration);
    }

    /// <summary>
    /// Interpolates fade overlay opacity from <paramref name="fromAlpha"/> to <paramref name="toAlpha"/>
    /// over <paramref name="durationOverride"/> seconds using unscaled time.
    /// </summary>
    public IEnumerator FadeRoutine(float fromAlpha, float toAlpha, float durationOverride)
    {
        if (fadeCanvasGroup == null) yield break;

        float duration = Mathf.Max(0f, durationOverride);
        if (duration <= 0f)
        {
            fadeCanvasGroup.alpha = Mathf.Clamp01(toAlpha);
            yield break;
        }

        float timer = 0f;
        while (timer < duration)
        {
            timer += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(timer / duration);
            fadeCanvasGroup.alpha = Mathf.Lerp(fromAlpha, toAlpha, t);
            yield return null;
        }
        fadeCanvasGroup.alpha = Mathf.Clamp01(toAlpha);
    }
}
