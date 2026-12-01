using System;
using System.Collections.Generic;

namespace KiriNoShima.Core
{
    /// <summary>
    /// Bus d'événements typé, très simple : les systèmes communiquent sans se référencer.
    /// Usage : EventBus.Subscribe&lt;MonEvent&gt;(Handler); EventBus.Publish(new MonEvent(...));
    /// Pensez à se désabonner dans OnDisable.
    /// </summary>
    public static class EventBus
    {
        private static readonly Dictionary<Type, Delegate> Handlers = new Dictionary<Type, Delegate>();

        public static void Subscribe<T>(Action<T> handler)
        {
            Handlers.TryGetValue(typeof(T), out var existing);
            Handlers[typeof(T)] = Delegate.Combine(existing, handler);
        }

        public static void Unsubscribe<T>(Action<T> handler)
        {
            if (!Handlers.TryGetValue(typeof(T), out var existing)) return;
            var remaining = Delegate.Remove(existing, handler);
            if (remaining == null) Handlers.Remove(typeof(T));
            else Handlers[typeof(T)] = remaining;
        }

        public static void Publish<T>(T evt)
        {
            if (Handlers.TryGetValue(typeof(T), out var d)) (d as Action<T>)?.Invoke(evt);
        }

        /// <summary>Vide tous les abonnements (utile quand on recharge le domaine désactivé).</summary>
        public static void Clear() => Handlers.Clear();

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Clear();
    }
}
