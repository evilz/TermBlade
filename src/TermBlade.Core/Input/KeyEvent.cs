namespace TermBlade.Core.Input;

/// <summary>
/// Represents key event.
/// </summary>
public class KeyEvent
{
  /// <summary>
  /// Gets or sets the name.
  /// </summary>
  public string Name { get; init; } = "";
  /// <summary>
  /// Gets or sets the key.
  /// </summary>
  public string Key { get; init; } = "";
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
  /// <summary>
  /// Gets or sets the meta.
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
  /// Gets or sets the default prevented.
  /// </summary>
  public bool DefaultPrevented { get; private set; }

  /// <summary>
  /// Prevent default.
  /// </summary>
  public void PreventDefault()
  {
    DefaultPrevented = true;
  }
}
