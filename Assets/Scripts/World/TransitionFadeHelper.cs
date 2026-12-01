using System.Collections;
using UnityEngine;

// Controls screen fade overlay alpha and transition fade coroutines for SceneTransitionManager.
public class TransitionFadeHelper
{
    private readonly CanvasGroup fadeCanvasGroup;
    private readonly float fadeDuration;

    public TransitionFadeHelper(CanvasGroup fadeCanvasGroup, float fadeDuration)
    {
        this.fadeCanvasGroup = fadeCanvasGroup;
        this.fadeDuration = fadeDuration;
    }

    // Sets fade overlay alpha and raycast blocking immediately.
    public void SetAlpha(float alpha, bool blockRaycasts)
    {
        if (fadeCanvasGroup == null) return;

        fadeCanvasGroup.alpha = Mathf.Clamp01(alpha);
        fadeCanvasGroup.blocksRaycasts = blockRaycasts;
    }

    // Interpolates fade overlay alpha between fromAlpha and toAlpha over fadeDuration using unscaled time.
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
