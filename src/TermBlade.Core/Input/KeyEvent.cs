namespace TermBlade.Core.Input;

/// <summary>
/// Describes a decoded key press and whether the focused control should handle it.
/// </summary>
public class KeyEvent
{
  /// <summary>
  /// Key name used for dispatch, including modifiers for keyboard shortcuts.
  /// </summary>
  public string Name { get; init; } = "";
  /// <summary>
  /// Decoded key identifier or printable text for this event.
  /// </summary>
  public string Key { get; init; } = "";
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
  /// <summary>
  /// Packed metadata recovered from the high bytes of the four channels.
  /// </summary>
  public bool Meta { get; init; }
  /// <summary>
  /// Single UTF-16 character, or null for special keys and supplementary characters. See <see cref="Key"/>.
  /// </summary>
  public char? Char { get; init; }

  /// <summary>Printable input including supplementary Unicode scalars, or null for shortcuts and navigation.</summary>
  public string? InputText
  {
    get
    {
      if (Ctrl || Alt) return null;
      if (Char is char ch && !char.IsSurrogate(ch)) return ch.ToString();
      return Key.Length == 2 && char.IsSurrogatePair(Key, 0) ? Key : null;
    }
  }
  /// <summary>
  /// True after a handler has consumed this event.
  /// </summary>
  public bool DefaultPrevented { get; private set; }

  /// <summary>
  /// Marks the event as handled so the renderer skips its default action.
  /// </summary>
  public void PreventDefault()
  {
    DefaultPrevented = true;
  }
}
