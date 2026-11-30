using System.Collections;
using UnityEngine;

public class TransitionFadeHelper
{
    private readonly CanvasGroup fadeCanvasGroup;
    private readonly float fadeDuration;

    public TransitionFadeHelper(CanvasGroup fadeCanvasGroup, float fadeDuration)
    {
        this.fadeCanvasGroup = fadeCanvasGroup;
        this.fadeDuration = fadeDuration;
    }

    public void SetAlpha(float alpha, bool blockRaycasts)
    {
        if (fadeCanvasGroup == null) return;

        fadeCanvasGroup.alpha = Mathf.Clamp01(alpha);
        fadeCanvasGroup.blocksRaycasts = blockRaycasts;
    }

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
