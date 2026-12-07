using UnityEngine;

namespace Lumenfall.UI.HUD
{
    /// <summary>
    /// Easing curves matching Hollow Knight PlayMaker/iTween HUD transitions.
    /// </summary>
    public enum HudEaseType
    {
        Linear = 21,
        EaseInSine = 12,
        EaseOutSine = 13,
        EaseInOutSine = 14,
        Spring = 22
    }

    /// <summary>
    /// Evaluates normalized easing curves and interpolations used across the HUD controllers.
    /// </summary>
    public static class HudEaseUtility
    {
        /// <summary>
        /// Evaluates a normalized curve factor in [0, 1] for <paramref name="easeType"/>.
        /// </summary>
        /// <param name="easeType">Target Hollow Knight easing curve.</param>
        /// <param name="t">Normalized elapsed time clamped to [0, 1].</param>
        /// <returns>Evaluated progress factor.</returns>
        public static float Evaluate(HudEaseType easeType, float t)
        {
            t = Mathf.Clamp01(t);
            switch (easeType)
            {
                case HudEaseType.EaseInSine:
                    return 1f - Mathf.Cos(t * (Mathf.PI * 0.5f));
                case HudEaseType.EaseOutSine:
                    return Mathf.Sin(t * (Mathf.PI * 0.5f));
                case HudEaseType.EaseInOutSine:
                    return -0.5f * (Mathf.Cos(Mathf.PI * t) - 1f);
                case HudEaseType.Spring:
                    t = (Mathf.Sin(t * Mathf.PI * (0.2f + 2.5f * t * t * t)) * Mathf.Pow(1f - t, 2.2f) + t)
                        * (1f + 1.2f * (1f - t));
                    return t;
                case HudEaseType.Linear:
                default:
                    return t;
            }
        }

        /// <summary>
        /// Interpolates between <paramref name="from"/> and <paramref name="to"/> using <paramref name="easeType"/>.
        /// </summary>
        public static float LerpUnclamped(float from, float to, HudEaseType easeType, float t)
        {
            float factor = Evaluate(easeType, t);
            return from + (to - from) * factor;
        }

        /// <summary>
        /// Interpolates between two vectors using <paramref name="easeType"/>.
        /// </summary>
        public static Vector3 LerpUnclamped(Vector3 from, Vector3 to, HudEaseType easeType, float t)
        {
            float factor = Evaluate(easeType, t);
            return new Vector3(
                from.x + (to.x - from.x) * factor,
                from.y + (to.y - from.y) * factor,
                from.z + (to.z - from.z) * factor);
        }

        /// <summary>
        /// Interpolates between two colors using <paramref name="easeType"/>.
        /// </summary>
        public static Color LerpColor(Color from, Color to, HudEaseType easeType, float t)
        {
            float factor = Mathf.Clamp01(Evaluate(easeType, t));
            return Color.LerpUnclamped(from, to, factor);
        }
    }
}
