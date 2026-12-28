namespace TermBlade.Core.Events;

/// <summary>
/// Dispatches callbacks synchronously in registration order. Each emission takes a snapshot.
/// Concurrent emissions may overlap. No callback runs under the subscription lock.
/// </summary>
public class EventEmitter
{
  private readonly Dictionary<string, Action<object?>[]> _handlers = new();

  /// <summary>Appends a subscription, allowing duplicate handlers.</summary>
  /// <param name="eventName">Case-sensitive event name.</param>
  /// <param name="handler">Callback invoked on the emitting thread.</param>
  public void On(string eventName, Action<object?> handler)
  {
    ArgumentNullException.ThrowIfNull(handler);
    lock (_handlers)
    {
      _handlers[eventName] = _handlers.TryGetValue(eventName, out var current)
          ? [.. current, handler] : [handler];
    }
  }

  /// <summary>Removes the first matching subscription from future emissions.</summary>
  /// <param name="eventName">Case-sensitive event name.</param>
  /// <param name="handler">The delegate registered with <see cref="On"/>.</param>
  public void Off(string eventName, Action<object?> handler)
  {
    lock (_handlers)
    {
      if (!_handlers.TryGetValue(eventName, out var current)) return;
      int index = Array.IndexOf(current, handler);
      if (index < 0) return;
      if (current.Length == 1) _handlers.Remove(eventName);
      else _handlers[eventName] = [.. current.AsSpan(0, index), .. current.AsSpan(index + 1)];
    }
  }

  /// <summary>Invokes a callback at most once, even during concurrent or recursive emissions.</summary>
  /// <param name="eventName">Case-sensitive event name.</param>
  /// <param name="handler">Callback removed before invocation.</param>
  public void Once(string eventName, Action<object?> handler)
  {
    ArgumentNullException.ThrowIfNull(handler);
    int invoked = 0;
    void Invoke(object? data)
    {
      if (Interlocked.Exchange(ref invoked, 1) != 0) return;
      Off(eventName, Invoke);
      handler(data);
    }
    On(eventName, Invoke);
  }

  /// <summary>Calls each subscriber until completion or the first exception, which propagates to the caller.</summary>
  /// <param name="eventName">Case-sensitive event name.</param>
  /// <param name="data">Optional payload shared by the callbacks.</param>
  public void Emit(string eventName, object? data = null)
  {
    Action<object?>[]? snapshot;
    lock (_handlers)
      if (!_handlers.TryGetValue(eventName, out snapshot)) return;
    foreach (var handler in snapshot) handler(data);
  }

  /// <summary>Clears subscriptions without interrupting emissions already in progress.</summary>
  /// <param name="eventName">Event to clear, or null to clear all events.</param>
  public void RemoveAllListeners(string? eventName = null)
  {
    lock (_handlers)
    {
      if (eventName == null) _handlers.Clear();
      else _handlers.Remove(eventName);
    }
  }
}
