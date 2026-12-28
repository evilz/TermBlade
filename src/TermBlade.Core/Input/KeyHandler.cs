using TermBlade.Core.Events;

namespace TermBlade.Core.Input;

/// <summary>
/// Routes decoded keyboard and pointer events to registered listeners.
/// </summary>
public class KeyHandler : EventEmitter
{
  /// <summary>
  /// Registers a typed listener for the named input event.
  /// </summary>
  /// <param name="eventName">Input channel such as keypress or mouse.</param>
  /// <param name="handler">Listener called for matching events.</param>
  public void On(string eventName, Action<KeyEvent> handler)
  {
    On(eventName, (object? data) =>
    {
      if (data is KeyEvent key) handler(key);
    });
  }

  /// <summary>
  /// Registers a typed listener for the named input event.
  /// </summary>
  /// <param name="eventName">Input channel such as keypress or mouse.</param>
  /// <param name="handler">Listener called for matching events.</param>
  public void On(string eventName, Action<MouseEvent> handler)
  {
    On(eventName, (object? data) =>
    {
      if (data is MouseEvent mouse) handler(mouse);
    });
  }

  /// <summary>
  /// Dispatches a decoded key to keypress listeners.
  /// </summary>
  /// <param name="key">Decoded key delivered by the input dispatcher.</param>
  public void EmitKey(KeyEvent key) => Emit("keypress", key);
  /// <summary>
  /// Dispatches a pointer event to mouse listeners.
  /// </summary>
  /// <param name="mouse">Decoded pointer activity.</param>
  public void EmitMouse(MouseEvent mouse) => Emit("mouse", mouse);
}
