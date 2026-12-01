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
    /// <param name="fadeDuration">Fade transition duration in seconds.</param>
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
    /// <param name="fromAlpha">Starting alpha opacity.</param>
    /// <param name="toAlpha">Target alpha opacity.</param>
    /// <returns>Coroutine enumerator advancing over <see cref="fadeDuration"/> seconds.</returns>
    public IEnumerator FadeRoutine(float fromAlpha, float toAlpha)
    {
        if (fadeCanvasGroup == null) yield break;

        float timer = 0f;
        while (timer < fadeDuration)
        {
            timer += Time.unscaledDeltaTime;
            float t = fadeDuration > 0f ? timer / fadeDuration : 1f;
            fadeCanvasGroup.alpha = Mathf.Lerp(fromAlpha, toAlpha, t);
            yield return null;
        }
        fadeCanvasGroup.alpha = toAlpha;
    }
}
