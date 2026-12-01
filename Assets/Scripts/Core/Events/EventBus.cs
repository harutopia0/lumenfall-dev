using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lumenfall.Core
{
    /// <summary>
    /// Global decoupled publish-subscribe bus for cross-system game events.
    /// Caches invocation arrays per event type to avoid per-frame allocations during <see cref="Publish{T}"/>.
    /// </summary>
    public static class EventBus
    {
        private static readonly Dictionary<Type, List<Delegate>> subscribers = new Dictionary<Type, List<Delegate>>();
        private static readonly Dictionary<Type, Delegate[]> cachedInvocationLists = new Dictionary<Type, Delegate[]>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            subscribers.Clear();
            cachedInvocationLists.Clear();
        }

        /// <summary>
        /// Registers a handler delegate for events of type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">The event struct type to listen for.</typeparam>
        /// <param name="handler">Callback invoked whenever <typeparamref name="T"/> is published.</param>
        public static void Subscribe<T>(Action<T> handler)
        {
            if (handler == null) return;
            Type eventType = typeof(T);

            if (!subscribers.TryGetValue(eventType, out var list))
            {
                list = new List<Delegate>();
                subscribers[eventType] = list;
            }

            if (!list.Contains(handler))
            {
                list.Add(handler);
                cachedInvocationLists[eventType] = list.ToArray();
            }
        }

        /// <summary>
        /// Unregisters a previously subscribed handler delegate for events of type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">The event struct type to unsubscribe from.</typeparam>
        /// <param name="handler">The handler instance originally passed to <see cref="Subscribe{T}"/>.</param>
        public static void Unsubscribe<T>(Action<T> handler)
        {
            if (handler == null) return;
            Type eventType = typeof(T);

            if (subscribers.TryGetValue(eventType, out var list))
            {
                if (list.Remove(handler))
                {
                    if (list.Count == 0)
                    {
                        subscribers.Remove(eventType);
                        cachedInvocationLists.Remove(eventType);
                    }
                    else
                    {
                        cachedInvocationLists[eventType] = list.ToArray();
                    }
                }
            }
        }

        /// <summary>
        /// Returns true if at least one active subscriber is registered for event type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">The event struct type to inspect.</typeparam>
        /// <returns><c>true</c> when at least one listener is registered; otherwise <c>false</c>.</returns>
        public static bool HasSubscribers<T>()
        {
            return cachedInvocationLists.TryGetValue(typeof(T), out Delegate[] invocationList) && invocationList.Length > 0;
        }

        /// <summary>
        /// Broadcasts <paramref name="eventData"/> to all registered listeners for <typeparamref name="T"/> without heap allocation.
        /// </summary>
        /// <typeparam name="T">The immutable event payload type.</typeparam>
        /// <param name="eventData">Event payload delivered to each listener.</param>
        public static void Publish<T>(T eventData)
        {
            Type eventType = typeof(T);

            if (cachedInvocationLists.TryGetValue(eventType, out Delegate[] invocationList))
            {
                for (int i = 0; i < invocationList.Length; i++)
                {
                    if (invocationList[i] is Action<T> action)
                    {
                        try
                        {
                            action.Invoke(eventData);
                        }
                        catch (Exception ex)
                        {
                            UnityEngine.Debug.LogError($"[EventBus] Error dispatching event {eventType.Name}: {ex}");
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Clears all registered subscribers across every event type.
        /// </summary>
        public static void Clear()
        {
            subscribers.Clear();
            cachedInvocationLists.Clear();
        }
    }
}
