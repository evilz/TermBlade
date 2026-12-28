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
    /// Gets or sets the codepoint.
    /// </summary>
    public int Codepoint { get; set; }
    /// <summary>
    /// Gets or sets the fg.
    /// </summary>
    public Rgba Fg { get; set; }
    /// <summary>
    /// Gets or sets the bg.
    /// </summary>
    public Rgba Bg { get; set; }
    /// <summary>
    /// Gets or sets the attributes.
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
    /// Empty.
    /// </summary>
    /// <param name="bg">The bg value.</param>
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
