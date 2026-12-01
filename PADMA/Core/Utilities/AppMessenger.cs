using System.Reflection;

namespace PADMA.Core.Utilities
{
    /// <summary>
    /// Drop-in replacement for the MAUI MessagingCenter, which is no longer public in .NET 10.
    /// Keeps the same contract: string messages, delivery matched by sender type (and argument type),
    /// subscribers are held weakly, callbacks run synchronously on the sending thread,
    /// and subscribing the same subscriber twice is allowed (both callbacks are invoked).
    /// </summary>
    public static class AppMessenger
    {
        private readonly record struct Key(string Message, Type SenderType, Type? ArgType);

        private sealed class Subscription
        {
            private readonly WeakReference _subscriber;
            private readonly MethodInfo _method;
            // Callback target: kept weakly when it is the subscriber itself (so the subscriber can be
            // collected), otherwise kept strongly (closure objects would be collected immediately).
            private readonly WeakReference? _weakTarget;
            private readonly object? _strongTarget;
            private readonly bool _isStatic;
            private readonly object? _source;

            public Subscription(object subscriber, Delegate callback, object? source)
            {
                _subscriber = new WeakReference(subscriber);
                _method = callback.Method;
                _source = source;
                _isStatic = callback.Target == null;

                if (ReferenceEquals(callback.Target, subscriber))
                    _weakTarget = new WeakReference(callback.Target);
                else
                    _strongTarget = callback.Target;
            }

            public object? Subscriber => _subscriber.Target;

            public bool IsAlive => _subscriber.IsAlive && (_isStatic || _strongTarget != null || _weakTarget!.IsAlive);

            public void Invoke(object sender, object? args, bool hasArgs)
            {
                if (_source != null && !ReferenceEquals(_source, sender))
                    return;

                var target = _isStatic ? null : _strongTarget ?? _weakTarget!.Target;
                if (!_isStatic && target == null)
                    return;

                var parameters = hasArgs ? new[] { sender, args } : new[] { sender };
                _method.Invoke(target, parameters);
            }
        }

        private static readonly Dictionary<Key, List<Subscription>> _subscriptions = new();
        private static readonly object _lock = new();

        public static void Send<TSender>(TSender sender, string message) where TSender : class
        {
            ArgumentNullException.ThrowIfNull(sender);
            InnerSend(new Key(message, typeof(TSender), null), sender, null, hasArgs: false);
        }

        public static void Send<TSender, TArgs>(TSender sender, string message, TArgs args) where TSender : class
        {
            ArgumentNullException.ThrowIfNull(sender);
            InnerSend(new Key(message, typeof(TSender), typeof(TArgs)), sender, args, hasArgs: true);
        }

        public static void Subscribe<TSender>(object subscriber, string message, Action<TSender> callback, TSender? source = null) where TSender : class
        {
            ArgumentNullException.ThrowIfNull(subscriber);
            ArgumentNullException.ThrowIfNull(callback);
            InnerSubscribe(new Key(message, typeof(TSender), null), new Subscription(subscriber, callback, source));
        }

        public static void Subscribe<TSender, TArgs>(object subscriber, string message, Action<TSender, TArgs> callback, TSender? source = null) where TSender : class
        {
            ArgumentNullException.ThrowIfNull(subscriber);
            ArgumentNullException.ThrowIfNull(callback);
            InnerSubscribe(new Key(message, typeof(TSender), typeof(TArgs)), new Subscription(subscriber, callback, source));
        }

        public static void Unsubscribe<TSender>(object subscriber, string message) where TSender : class
            => InnerUnsubscribe(new Key(message, typeof(TSender), null), subscriber);

        public static void Unsubscribe<TSender, TArgs>(object subscriber, string message) where TSender : class
            => InnerUnsubscribe(new Key(message, typeof(TSender), typeof(TArgs)), subscriber);

        private static void InnerSubscribe(Key key, Subscription subscription)
        {
            lock (_lock)
            {
                if (!_subscriptions.TryGetValue(key, out var list))
                    _subscriptions[key] = list = new List<Subscription>();
                list.Add(subscription);
            }
        }

        private static void InnerUnsubscribe(Key key, object subscriber)
        {
            lock (_lock)
            {
                if (!_subscriptions.TryGetValue(key, out var list))
                    return;
                list.RemoveAll(s => !s.IsAlive || ReferenceEquals(s.Subscriber, subscriber));
                if (list.Count == 0)
                    _subscriptions.Remove(key);
            }
        }

        private static void InnerSend(Key key, object sender, object? args, bool hasArgs)
        {
            List<Subscription> snapshot;
            lock (_lock)
            {
                if (!_subscriptions.TryGetValue(key, out var list))
                    return;
                list.RemoveAll(s => !s.IsAlive);
                snapshot = list.ToList();
            }

            foreach (var subscription in snapshot)
            {
                // A callback may unsubscribe other subscribers; skip the ones removed meanwhile.
                lock (_lock)
                {
                    if (!_subscriptions.TryGetValue(key, out var current) || !current.Contains(subscription))
                        continue;
                }

                try
                {
                    subscription.Invoke(sender, args, hasArgs);
                }
                catch (TargetInvocationException ex) when (ex.InnerException != null)
                {
                    System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
                }
            }
        }
    }
}
