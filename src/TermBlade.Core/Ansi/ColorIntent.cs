namespace TermBlade.Core.Ansi
{
  /// <summary>
  /// Records how the terminal should emit the color:
  /// literal RGB (38;2;r;g;b), indexed palette (38;5;n), or terminal default (39/49).
  /// </summary>
  public enum ColorIntent : byte
  {
    /// <summary>
    /// Emit the supplied red, green and blue components directly.
    /// </summary>
    Rgb = 0,
    /// <summary>
    /// Refer to a terminal palette slot when emitting ANSI.
    /// </summary>
    Indexed = 1,
    /// <summary>
    /// Use the terminal's configured default color.
    /// </summary>
    Default = 2,
  }
}
