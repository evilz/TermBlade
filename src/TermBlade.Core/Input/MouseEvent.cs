namespace TermBlade.Core.Input;

/// <summary>
/// Defines mouse button values.
/// </summary>
public enum MouseButton
{
  /// <summary>No button is associated with this event.</summary>
  None,
  /// <summary>Primary mouse button.</summary>
  Left,
  /// <summary>Middle button or wheel press.</summary>
  Middle,
  /// <summary>Secondary mouse button.</summary>
  Right,
  /// <summary>Scroll toward earlier rows.</summary>
  WheelUp,
  /// <summary>Scroll toward later rows.</summary>
  WheelDown,
}

/// <summary>
/// Represents mouse event.
/// </summary>
public class MouseEvent
{
  /// <summary>
  /// Gets or sets the x.
  /// </summary>
  public int X { get; init; }
  /// <summary>
  /// Gets or sets the y.
  /// </summary>
  public int Y { get; init; }
  /// <summary>
  /// Gets or sets the button.
  /// </summary>
  public MouseButton Button { get; init; }
  /// <summary>
  /// Gets or sets the pressed.
  /// </summary>
  public bool Pressed { get; init; }
  /// <summary>
  /// Gets or sets the ctrl.
  /// </summary>
  public bool Ctrl { get; init; }
  /// <summary>
  /// Gets or sets the alt.
  /// </summary>
  public bool Alt { get; init; }
  /// <summary>
  /// Gets or sets the shift.
  /// </summary>
  public bool Shift { get; init; }
}
