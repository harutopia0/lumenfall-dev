using UnityEngine;

namespace Lumenfall.Core
{
    /// <summary>
    /// Attached to pooled prefab instances to cache <see cref="IPoolable"/> callbacks and return cleanly to <see cref="PoolManager"/>.
    /// </summary>
    public class PooledObject : MonoBehaviour
    {
        /// <summary>
        /// Gets the originating prefab template assigned when this instance was created by <see cref="PoolManager"/>.
        /// </summary>
        public GameObject SourcePrefab { get; internal set; }

        private IPoolable[] cachedPoolables;
        private bool hasCachedPoolables;

        /// <summary>
        /// Returns this instance to <see cref="PoolManager"/> or destroys it if no pool manager is active.
        /// </summary>
        public void ReturnToPool()
        {
            if (PoolManager.HasInstance)
            {
                PoolManager.Instance.Despawn(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        internal void EnsurePoolablesCached()
        {
            if (hasCachedPoolables) return;
            cachedPoolables = GetComponentsInChildren<IPoolable>(true);
            hasCachedPoolables = true;
        }

        internal void NotifySpawnFromPool()
        {
            EnsurePoolablesCached();
            for (int i = 0; i < cachedPoolables.Length; i++)
            {
                cachedPoolables[i].OnSpawnFromPool();
            }
        }

        internal void NotifyReturnToPool()
        {
            EnsurePoolablesCached();
            for (int i = 0; i < cachedPoolables.Length; i++)
            {
                cachedPoolables[i].OnReturnToPool();
            }
        }

        private void OnDestroy()
        {
            if (PoolManager.HasInstance)
            {
                PoolManager.Instance.UnregisterDestroyedInstance(gameObject);
            }
        }
    }
}
