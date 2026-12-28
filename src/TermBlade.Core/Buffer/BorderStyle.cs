using System;

namespace TermBlade.Core.Buffer
{
  /// <summary>
  /// Selects the glyph set for corners and strokes.
  /// </summary>
  public enum BorderStyle
  {
    /// <summary>Thin box-drawing strokes.</summary>
    Single,
    /// <summary>Double horizontal and vertical strokes.</summary>
    Double,
    /// <summary>Thin strokes with rounded corners.</summary>
    Rounded,
    /// <summary>Thick horizontal and vertical strokes.</summary>
    Heavy,
  }

  /// <summary>
  /// Combine flags to draw specific edges of a rectangle.
  /// </summary>
  [Flags]
  public enum BorderSides
  {
    /// <summary>Draw no edges.</summary>
    None = 0,
    /// <summary>Include the first row.</summary>
    Top = 1,
    /// <summary>Include the last column.</summary>
    Right = 2,
    /// <summary>Include the last row.</summary>
    Bottom = 4,
    /// <summary>Include the first column.</summary>
    Left = 8,
    /// <summary>Include all four edges.</summary>
    All = 15,
  }

  /// <summary>
  /// Places text within the columns available for a line.
  /// </summary>
  public enum TextAlignment
  {
    /// <summary>Start at the left edge.</summary>
    Left,
    /// <summary>Center between the horizontal bounds.</summary>
    Center,
    /// <summary>End at the right edge.</summary>
    Right,
  }

  /// <summary>
  /// Stores corner and edge glyphs for drawing a rectangular border.
  /// </summary>
  public static class BorderChars
  {
    // Index layout: 0=topLeft, 1=topRight, 2=bottomLeft, 3=bottomRight,
    //               4=horizontal, 5=vertical, 6=topT, 7=bottomT, 8=leftT, 9=rightT, 10=cross
    /// <summary>
    /// Uses single-line box drawing characters.
    /// </summary>
    public static readonly int[] Single = { '┌', '┐', '└', '┘', '─', '│', '┬', '┴', '├', '┤', '┼' };
    /// <summary>
    /// Uses double-line box drawing characters.
    /// </summary>
    public static readonly int[] Double = { '╔', '╗', '╚', '╝', '═', '║', '╦', '╩', '╠', '╣', '╬' };
    /// <summary>
    /// Uses curved corners with single-line edges.
    /// </summary>
    public static readonly int[] Rounded = { '╭', '╮', '╰', '╯', '─', '│', '┬', '┴', '├', '┤', '┼' };
    /// <summary>
    /// Uses thick strokes for the box outline.
    /// </summary>
    public static readonly int[] Heavy = { '┏', '┓', '┗', '┛', '━', '┃', '┳', '┻', '┣', '┫', '╋' };

    /// <summary>
    /// Selects border glyphs for the requested stroke style.
    /// </summary>
    /// <param name="style">Name of the line or text style to use.</param>
    public static int[] GetChars(BorderStyle style) => style switch
    {
      BorderStyle.Double => Double,
      BorderStyle.Rounded => Rounded,
      BorderStyle.Heavy => Heavy,
      _ => Single,
    };
  }
}
