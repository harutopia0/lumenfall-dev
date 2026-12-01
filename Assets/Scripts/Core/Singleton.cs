using UnityEngine;

namespace Lumenfall.Core
{
    internal static class SingletonReset
    {
        internal static event System.Action OnReset;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAll()
        {
            OnReset?.Invoke();
        }
    }

    /// <summary>
    /// Generic scene-scoped singleton base class with static Domain-Reload-safe reset support.
    /// </summary>
    /// <typeparam name="T">Concrete MonoBehaviour manager type.</typeparam>
    public abstract class Singleton<T> : MonoBehaviour where T : MonoBehaviour
    {
        protected static T instance;
        private static readonly object lockObj = new object();

        static Singleton()
        {
            SingletonReset.OnReset += () => instance = null;
        }

        /// <summary>
        /// Gets the active singleton instance, resolving it from loaded scenes if needed.
        /// </summary>
        public static T Instance
        {
            get
            {
                lock (lockObj)
                {
                    if (instance == null)
                    {
                        instance = Object.FindAnyObjectByType<T>();
                    }
                    return instance;
                }
            }
            protected set => instance = value;
        }

        /// <summary>
        /// Gets whether a singleton instance is currently assigned and alive.
        /// </summary>
        public static bool HasInstance => instance != null;

        /// <summary>
        /// Registers this component as the singleton instance or destroys duplicates.
        /// </summary>
        protected virtual void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this as T;
        }

        /// <summary>
        /// Clears the static singleton reference when the active instance is destroyed.
        /// </summary>
        protected virtual void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }
    }
}
