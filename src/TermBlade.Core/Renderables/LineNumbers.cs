using TermBlade.Core.Ansi;
using TermBlade.Core.Rendering;

namespace TermBlade.Core.Renderables;

/// <summary>
/// Draws a numbered gutter beside a text viewport.
/// </summary>
public class LineNumbersRenderable : Renderable
{
  /// <summary>
  /// Total number of lines to display.
  /// </summary>
  public int LineCount { get; set; } = 0;
  /// <summary>
  /// Starting line number.
  /// </summary>
  public int StartLine { get; set; } = 1;
  /// <summary>
  /// Foreground color for line numbers.
  /// </summary>
  public string? Fg { get; set; } = "#666666";
  /// <summary>
  /// Background color.
  /// </summary>
  public string? Bg { get; set; }

  /// <summary>
  /// Draws a numbered gutter beside a text viewport.
  /// </summary>
  /// <param name="renderer">Host for focus and frame requests, or null for standalone rendering.</param>
  public LineNumbersRenderable(CliRenderer? renderer) : base(renderer) { }

  /// <inheritdoc />
  protected override void RenderSelf(RenderBuffer buffer, double deltaTime)
  {
    int x = ScreenX, y = ScreenY, w = ComputedWidth, h = ComputedHeight;
    if (w <= 0 || h <= 0) return;

    var fg = Fg != null ? Rgba.FromCss(Fg) : Rgba.FromInts(100, 100, 100);
    var bg = Bg != null ? Rgba.FromCss(Bg) : Rgba.FromInts(0, 0, 0, 0);

    for (int row = 0; row < h && row < LineCount; row++)
    {
      var num = (StartLine + row).ToString().PadLeft(w);
      if (num.Length > w) num = num[..w];
      buffer.DrawText(x, y + row, num, fg, bg);
    }
  }
}
