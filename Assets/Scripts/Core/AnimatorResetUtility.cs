using UnityEngine;

namespace Lumenfall.Core
{
    /// <summary>
    /// Provides safe, null- and hierarchy-guarded reset helpers for pooled <see cref="Animator"/> and <see cref="ParticleSystem"/> components.
    /// </summary>
    public static class AnimatorResetUtility
    {
        /// <summary>
        /// Safely rebinds and evaluates <paramref name="animator"/> at time 0 only when it is active in the hierarchy and has a controller.
        /// </summary>
        /// <param name="animator">Target animator component to reset.</param>
        /// <returns><c>true</c> if the animator was active and reset; otherwise <c>false</c>.</returns>
        public static bool TryRebindAndEvaluate(Animator animator)
        {
            if (animator == null || !animator.isActiveAndEnabled || !animator.gameObject.activeInHierarchy)
            {
                return false;
            }

            if (animator.runtimeAnimatorController == null)
            {
                return false;
            }

            animator.Rebind();
            animator.Update(0f);
            return true;
        }

        /// <summary>
        /// Clears and restarts <paramref name="particleSystem"/> only when its GameObject is active in the hierarchy.
        /// </summary>
        /// <param name="particleSystem">Target particle system component to replay.</param>
        public static void TryResetAndPlay(ParticleSystem particleSystem)
        {
            if (particleSystem == null || !particleSystem.gameObject.activeInHierarchy)
            {
                return;
            }

            particleSystem.Clear(true);
            particleSystem.Play(true);
        }
    }
}
