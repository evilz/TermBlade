using TermBlade.Core.Ansi;
using TermBlade.Core.Buffer;
using System.Globalization;
using TermBlade.Core.Layout;
using TermBlade.Core.Rendering;

namespace TermBlade.Core.Renderables;

/// <summary>
/// Draws a string with optional wrapping and alignment.
/// </summary>
public class TextOptions
{
  /// <summary>
  /// The text content to display.
  /// </summary>
  public string Content { get; set; } = "";
  /// <summary>
  /// Foreground color as hex string (e.g. #ffffff).
  /// </summary>
  public string? Fg { get; set; }
  /// <summary>
  /// Background color as hex string.
  /// </summary>
  public string? Bg { get; set; }
  /// <summary>
  /// Text alignment: left, center, or right.
  /// </summary>
  public string TextAlign { get; set; } = "left";
  /// <summary>
  /// Whether to wrap text at component boundary.
  /// </summary>
  public bool Wrap { get; set; } = true;
  /// <summary>
  /// Text formatting: Bold, Dim, Italic, Underline, Blink, Inverse, Strikethrough.
  /// </summary>
  public TextAttributes Attributes { get; set; } = TextAttributes.None;
  /// <summary>
  /// Requested horizontal extent in cells, a percentage or an automatic size.
  /// </summary>
  public object? Width { get; set; }
  /// <summary>
  /// Requested vertical extent in rows, a percentage or an automatic size.
  /// </summary>
  public object? Height { get; set; }
  /// <summary>
  /// Relative share of positive free space. Zero disables growth.
  /// </summary>
  public float FlexGrow { get; set; } = 0;
}

/// <summary>
/// Draws a string with optional wrapping and alignment.
/// </summary>
public class TextRenderable : Renderable
{
  /// <summary>
  /// The text content to display.
  /// </summary>
  public string Content { get; set; }
  /// <summary>
  /// Foreground color as hex string (e.g. #ffffff).
  /// </summary>
  public string? Fg { get; set; }
  /// <summary>
  /// Background color as hex string.
  /// </summary>
  public string? Bg { get; set; }
  /// <summary>
  /// Text alignment: left, center, or right.
  /// </summary>
  public string TextAlign { get; set; }
  /// <summary>
  /// Whether to wrap text at component boundary.
  /// </summary>
  public bool Wrap { get; set; }
  /// <summary>
  /// Text formatting: Bold, Dim, Italic, Underline, Blink, Inverse, Strikethrough.
  /// </summary>
  public TextAttributes Attributes { get; set; }

  /// <summary>
  /// Draws a string with optional wrapping and alignment.
  /// </summary>
  /// <param name="renderer">Renderer responsible for scheduling frames.</param>
  /// <param name="options">Initial configuration for this instance.</param>
  public TextRenderable(CliRenderer? renderer, TextOptions? options = null) : base(renderer)
  {
    var opts = options ?? new TextOptions();
    Content = opts.Content;
    Fg = opts.Fg;
    Bg = opts.Bg;
    TextAlign = opts.TextAlign;
    Wrap = opts.Wrap;
    Attributes = opts.Attributes;
    LayoutNode.FlexGrow = opts.FlexGrow;
    if (opts.Width != null) SetInitialWidth(opts.Width);
    if (opts.Height != null) SetInitialHeight(opts.Height);
  }

  /// <inheritdoc />
  protected override void RenderSelf(RenderBuffer buffer, double deltaTime)
  {
    int x = ScreenX, y = ScreenY, w = ComputedWidth, h = ComputedHeight;
    if (w <= 0 || h <= 0) return;

    var fg = Fg != null ? Rgba.FromCss(Fg) : Rgba.FromInts(255, 255, 255);
    var bg = Bg != null ? Rgba.FromCss(Bg) : Rgba.FromValues(0, 0, 0, 0);

    var previousClip = buffer.Clip;
    try
    {
      buffer.IntersectClip(x, y, w, h);
      if (!Content.Contains('\n') && (!Wrap || CellBuffer.GetTextWidth(Content) <= w))
      {
        DrawLine(Content, 0);
        return;
      }

      IReadOnlyList<string> lines = Wrap ? WrapText(Content, w) : Content.Split('\n');
      for (int i = 0; i < lines.Count && i < h; i++)
        DrawLine(lines[i], i);
    }
    finally
    {
      buffer.Clip = previousClip;
    }

    void DrawLine(string line, int row)
    {
      int offset = TextAlign switch
      {
        "center" => Math.Max(0, (w - CellBuffer.GetTextWidth(line)) / 2),
        "right" => Math.Max(0, w - CellBuffer.GetTextWidth(line)),
        _ => 0
      };
      buffer.DrawText(x + offset, y + row, line, fg, bg, Attributes);
    }
  }

  private static List<string> WrapText(string text, int maxWidth)
  {
    var result = new List<string>();
    if (maxWidth <= 0) return result;

    foreach (var paragraph in text.Split('\n'))
    {
      if (CellBuffer.GetTextWidth(paragraph.AsSpan()) <= maxWidth)
      {
        result.Add(paragraph);
        continue;
      }

      var current = new System.Text.StringBuilder();
      int currentWidth = 0;

      void AppendWord(string word)
      {
        var remaining = word.AsSpan();
        while (!remaining.IsEmpty)
        {
          int graphemeLength = StringInfo.GetNextTextElementLength(remaining);
          var grapheme = remaining[..graphemeLength];
          int graphemeWidth = CellBuffer.GraphemeWidth(grapheme);
          if (currentWidth + graphemeWidth > maxWidth && current.Length > 0)
          {
            result.Add(current.ToString());
            current.Clear();
            currentWidth = 0;
          }

          current.Append(grapheme);
          currentWidth += graphemeWidth;
          remaining = remaining[graphemeLength..];
        }
      }

      foreach (var word in paragraph.Split(' '))
      {
        int wordWidth = CellBuffer.GetTextWidth(word.AsSpan());
        if (current.Length == 0)
        {
          AppendWord(word);
        }
        else if (currentWidth + 1 + wordWidth <= maxWidth)
        {
          current.Append(' ');
          currentWidth++;
          AppendWord(word);
        }
        else
        {
          result.Add(current.ToString());
          current.Clear();
          currentWidth = 0;
          AppendWord(word);
        }
      }

      if (current.Length > 0)
        result.Add(current.ToString());
    }

    return result;
  }
}
