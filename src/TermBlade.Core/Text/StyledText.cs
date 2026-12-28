using System.Collections.Generic;
using TermBlade.Core.Ansi;

namespace TermBlade.Core.Text
{
  /// <summary>A single styled run of text.</summary>
  public sealed class StyledChunk
  {
    /// <summary>
    /// Characters belonging to this text run.
    /// </summary>
    public string Text { get; set; }
    /// <summary>
    /// Foreground color used to draw the glyphs.
    /// </summary>
    public Rgba? Fg { get; set; }
    /// <summary>
    /// Background color behind the glyphs.
    /// </summary>
    public Rgba? Bg { get; set; }
    /// <summary>
    /// Terminal style flags applied to the text.
    /// </summary>
    public TextAttributes Attributes { get; set; }
    /// <summary>
    /// Hyperlink target associated with this run, if present.
    /// </summary>
    public string? Link { get; set; }

    /// <summary>
    /// Creates a run of text that shares one set of styles.
    /// </summary>
    /// <param name="text">Source text for the operation.</param>
    /// <param name="fg">Foreground text color.</param>
    /// <param name="bg">Background fill color.</param>
    /// <param name="attrs">Style flags to apply to the text.</param>
    /// <param name="link">Optional hyperlink target for the run.</param>
    public StyledChunk(string text, Rgba? fg = null, Rgba? bg = null,
                       TextAttributes attrs = TextAttributes.None, string? link = null)
    {
      Text = text; Fg = fg; Bg = bg; Attributes = attrs; Link = link;
    }
  }

  /// <summary>A sequence of styled text chunks — the C# equivalent of the TS StyledText type.</summary>
  public sealed class StyledText
  {
    /// <summary>
    /// Ordered text runs with their individual styles.
    /// </summary>
    public List<StyledChunk> Chunks { get; } = new();

    /// <summary>
    /// Creates styled text from one plain string.
    /// </summary>
    /// <param name="text">Source text for the operation.</param>
    public static StyledText FromString(string text) =>
        new StyledText { Chunks = { new StyledChunk(text) } };

    /// <summary>
    /// Concatenates the text runs without color or link information.
    /// </summary>
    public string ToPlainText()
    {
      var sb = new System.Text.StringBuilder();
      foreach (var c in Chunks) sb.Append(c.Text);
      return sb.ToString();
    }

    /// <summary>
    /// Number of UTF-16 code units in the text.
    /// </summary>
    public int Length => ToPlainText().Replace("\n", "").Length;
  }
}
