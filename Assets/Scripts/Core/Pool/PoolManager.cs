using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Lumenfall.Core
{
    /// <summary>
    /// Global object pool coordinator that prewarms, spawns, and recycles runtime VFX and projectiles.
    /// </summary>
    public class PoolManager : PersistentSingleton<PoolManager>
    {
        private readonly Dictionary<GameObject, Queue<GameObject>> poolDictionary = new Dictionary<GameObject, Queue<GameObject>>();
        private readonly Dictionary<GameObject, GameObject> instanceToPrefabMap = new Dictionary<GameObject, GameObject>();
        private readonly Dictionary<GameObject, PooledObject> instanceToPooledMap = new Dictionary<GameObject, PooledObject>();
        private readonly HashSet<GameObject> activeInstances = new HashSet<GameObject>();

        [Header("Pool Settings")]
        [SerializeField] private int defaultPoolSize = 10;

        /// <summary>
        /// Pre-instantiates pooled instances for <paramref name="prefab"/> so runtime spawns avoid hitching.
        /// </summary>
        /// <param name="prefab">Source prefab to prewarm.</param>
        /// <param name="count">Number of instances to create, or zero to use the default pool size.</param>
        public void Prewarm(GameObject prefab, int count = 0)
        {
            if (prefab == null) return;
            int targetCount = count > 0 ? count : defaultPoolSize;

            if (!poolDictionary.TryGetValue(prefab, out var queue))
            {
                queue = new Queue<GameObject>();
                poolDictionary[prefab] = queue;
            }

            for (int i = 0; i < targetCount; i++)
            {
                GameObject obj = CreateNewInstance(prefab);
                obj.SetActive(false);
                queue.Enqueue(obj);
            }
        }

        /// <summary>
        /// Retrieves an inactive pooled instance of <paramref name="prefab"/> (or creates one) and activates it at the given pose.
        /// </summary>
        /// <param name="prefab">Prefab template to spawn.</param>
        /// <param name="position">World spawn position.</param>
        /// <param name="rotation">World spawn rotation.</param>
        /// <param name="parent">Optional parent transform, or <c>null</c> for scene root.</param>
        /// <returns>The activated GameObject instance, or <c>null</c> if <paramref name="prefab"/> is null.</returns>
        public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            if (prefab == null) return null;

            if (!poolDictionary.TryGetValue(prefab, out var queue))
            {
                queue = new Queue<GameObject>();
                poolDictionary[prefab] = queue;
            }

            GameObject obj = null;
            while (queue.Count > 0)
            {
                obj = queue.Dequeue();
                if (obj != null) break;
            }

            if (obj == null)
            {
                obj = CreateNewInstance(prefab);
            }

            obj.transform.SetParent(parent, false);
            obj.transform.position = position;
            obj.transform.rotation = rotation;
            obj.SetActive(true);
            activeInstances.Add(obj);

            if (instanceToPooledMap.TryGetValue(obj, out PooledObject pooled) && pooled != null)
            {
                pooled.NotifySpawnFromPool();
            }

            return obj;
        }

        /// <summary>
        /// Notifies poolables, deactivates <paramref name="instance"/>, and returns it to its prefab queue.
        /// </summary>
        /// <param name="instance">Active pooled GameObject to recycle.</param>
        public void Despawn(GameObject instance)
        {
            if (instance == null) return;

            if (!instanceToPrefabMap.TryGetValue(instance, out var prefab))
            {
                Destroy(instance);
                return;
            }

            if (instanceToPooledMap.TryGetValue(instance, out PooledObject pooled) && pooled != null)
            {
                pooled.NotifyReturnToPool();
            }

            activeInstances.Remove(instance);
            instance.SetActive(false);
            instance.transform.SetParent(transform, false);

            if (!poolDictionary.TryGetValue(prefab, out var queue))
            {
                queue = new Queue<GameObject>();
                poolDictionary[prefab] = queue;
            }

            queue.Enqueue(instance);
        }

        /// <summary>
        /// Schedules <paramref name="instance"/> to be despawned after <paramref name="delay"/> seconds.
        /// </summary>
        /// <param name="instance">Active pooled GameObject to recycle.</param>
        /// <param name="delay">Delay in seconds before calling <see cref="Despawn(GameObject)"/>.</param>
        public void Despawn(GameObject instance, float delay)
        {
            if (instance == null) return;
            StartCoroutine(DespawnRoutine(instance, delay));
        }

        internal void UnregisterDestroyedInstance(GameObject instance)
        {
            if (ReferenceEquals(instance, null)) return;
            activeInstances.Remove(instance);
            instanceToPrefabMap.Remove(instance);
            instanceToPooledMap.Remove(instance);
        }

        /// <summary>
        /// Immediately returns all currently active pooled instances back to their pools (e.g. on scene unload).
        /// </summary>
        public void RecycleAllActive()
        {
            StopAllCoroutines();
            if (activeInstances.Count == 0) return;

            List<GameObject> snapshot = new List<GameObject>(activeInstances);
            for (int i = 0; i < snapshot.Count; i++)
            {
                GameObject instance = snapshot[i];
                if (instance != null)
                {
                    Despawn(instance);
                }
            }
            activeInstances.Clear();
        }

        private IEnumerator DespawnRoutine(GameObject instance, float delay)
        {
            yield return new WaitForSeconds(delay);
            Despawn(instance);
        }

        private GameObject CreateNewInstance(GameObject prefab)
        {
            GameObject obj = Instantiate(prefab, transform);
            PooledObject pooled = obj.GetComponent<PooledObject>();
            if (pooled == null)
            {
                pooled = obj.AddComponent<PooledObject>();
            }
            pooled.SourcePrefab = prefab;
            pooled.EnsurePoolablesCached();
            instanceToPrefabMap[obj] = prefab;
            instanceToPooledMap[obj] = pooled;
            return obj;
        }

        /// <summary>
        /// Destroys all pooled inactive objects and clears internal tracking dictionaries.
        /// </summary>
        public void ClearPools()
        {
            foreach (var kvp in poolDictionary)
            {
                while (kvp.Value.Count > 0)
                {
                    GameObject obj = kvp.Value.Dequeue();
                    if (obj != null) Destroy(obj);
                }
            }
            poolDictionary.Clear();
            instanceToPrefabMap.Clear();
            instanceToPooledMap.Clear();
        }
    }
}
