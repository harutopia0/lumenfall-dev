using UnityEngine;

namespace Lumenfall.Core
{
    public class PooledObject : MonoBehaviour
    {
        public GameObject SourcePrefab { get; internal set; }

        private IPoolable[] cachedPoolables;
        private bool hasCachedPoolables;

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
