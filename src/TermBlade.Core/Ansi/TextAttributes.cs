namespace TermBlade.Core.Ansi;

/// <summary>Bit flags for standard ANSI text attributes.</summary>
[Flags]
public enum TextAttributes : uint
{
  /// <summary>
  /// Draw text without additional styling.
  /// </summary>
  None = 0,
  /// <summary>
  /// Requests increased glyph weight or intensity.
  /// </summary>
  Bold = 1 << 0,
  /// <summary>
  /// Requests reduced text intensity.
  /// </summary>
  Dim = 1 << 1,
  /// <summary>
  /// Requests slanted letter forms.
  /// </summary>
  Italic = 1 << 2,
  /// <summary>
  /// Draws a line below the text.
  /// </summary>
  Underline = 1 << 3,
  /// <summary>
  /// Requests blinking text on terminals that support it.
  /// </summary>
  Blink = 1 << 4,
  /// <summary>
  /// Exchanges foreground and background colors.
  /// </summary>
  Inverse = 1 << 5,
  /// <summary>
  /// Conceals the glyphs while preserving their positions.
  /// </summary>
  Hidden = 1 << 6,
  /// <summary>
  /// Draws a line through the text.
  /// </summary>
  Strikethrough = 1 << 7,
}
