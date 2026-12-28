using TermBlade.Core.Ansi;

namespace TermBlade.Core.Buffer
{
  /// <summary>A single terminal cell: codepoint + foreground/background colors + attributes.</summary>
  public struct Cell
  {
    /// <summary>
    /// Gets or sets the complete grapheme rendered in this cell. When null, <see cref="Codepoint"/>
    /// contains the character for backwards compatibility.
    /// </summary>
    public string? Grapheme { get; set; }
    /// <summary>
    /// Unicode scalar stored for a simple cell.
    /// </summary>
    public int Codepoint { get; set; }
    /// <summary>
    /// Foreground color used to draw the glyphs.
    /// </summary>
    public Rgba Fg { get; set; }
    /// <summary>
    /// Background color behind the glyphs.
    /// </summary>
    public Rgba Bg { get; set; }
    /// <summary>
    /// Terminal style flags applied to the text.
    /// </summary>
    public TextAttributes Attributes { get; set; }

    internal readonly void AppendTo(System.Text.StringBuilder output)
    {
      if (Codepoint == 0) return;
      if (Grapheme != null) output.Append(Grapheme);
      else if (Codepoint <= char.MaxValue) output.Append((char)Codepoint);
      else
      {
        Span<char> pair = stackalloc char[2];
        new System.Text.Rune(Codepoint).EncodeToUtf16(pair);
        output.Append(pair);
      }
    }

    /// <summary>
    /// Blank value used for an unoccupied position.
    /// </summary>
    /// <param name="bg">Background fill color.</param>
    public static Cell Empty(Rgba bg) => new Cell
    {
      Codepoint = ' ',
      Grapheme = null,
      Fg = Rgba.FromInts(255, 255, 255),
      Bg = bg,
      Attributes = TextAttributes.None,
    };
  }
}
