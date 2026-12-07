using UnityEngine;

namespace Lumenfall.VFX
{
    /// <summary>
    /// Keeps positive world X/Y scale so parent facing flips do not mirror child particles or invert emitters.
    /// </summary>
    [DisallowMultipleComponent]
    public class KeepWorldScalePositive : MonoBehaviour
    {
        [SerializeField] private bool x = true;
        [SerializeField] private bool y = false;

        private void OnEnable()
        {
            EnsurePositiveScale();
        }

        private void LateUpdate()
        {
            EnsurePositiveScale();
        }

        /// <summary>
        /// Flips local scale axes when world <see cref="Transform.lossyScale"/> goes negative on guarded axes.
        /// </summary>
        public void EnsurePositiveScale()
        {
            Vector3 lossy = transform.lossyScale;
            Vector3 local = transform.localScale;
            bool changed = false;

            if (x && lossy.x < 0f)
            {
                local.x = -local.x;
                changed = true;
            }

            if (y && lossy.y < 0f)
            {
                local.y = -local.y;
                changed = true;
            }

            if (changed)
            {
                transform.localScale = local;
            }
        }
    }
}
