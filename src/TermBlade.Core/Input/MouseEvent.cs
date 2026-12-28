namespace TermBlade.Core.Input;

/// <summary>
/// Identifies button actions and wheel directions in pointer events.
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
/// Describes pointer coordinates, button activity and modifier keys.
/// </summary>
public class MouseEvent
{
  /// <summary>
  /// Horizontal pointer position in terminal cells.
  /// </summary>
  public int X { get; init; }
  /// <summary>
  /// Vertical pointer position in terminal rows.
  /// </summary>
  public int Y { get; init; }
  /// <summary>
  /// Identifies the mouse button or wheel action.
  /// </summary>
  public MouseButton Button { get; init; }
  /// <summary>
  /// Distinguishes a button press from a release.
  /// </summary>
  public bool Pressed { get; init; }
  /// <summary>
  /// True when the Control modifier was pressed.
  /// </summary>
  public bool Ctrl { get; init; }
  /// <summary>
  /// True when the Alt modifier was pressed.
  /// </summary>
  public bool Alt { get; init; }
  /// <summary>
  /// True when the Shift modifier was pressed.
  /// </summary>
  public bool Shift { get; init; }
}
