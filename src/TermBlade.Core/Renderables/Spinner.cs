using TermBlade.Core.Ansi;
using TermBlade.Core.Buffer;
using TermBlade.Core.Rendering;

namespace TermBlade.Core.Renderables;

/// <summary>
/// Cycles through frames while work is pending and replaces them with a completion message.
/// </summary>
public class SpinnerRenderable : Renderable
{
  private static readonly string[] DefaultFrames = ["⠋", "⠙", "⠹", "⠸", "⠼", "⠴", "⠦", "⠧", "⠇", "⠏"];

  /// <summary>
  /// Caption drawn one column after the frame and clipped to the available cells.
  /// </summary>
  public string Title { get; set; } = "";
  /// <summary>
  /// Ordered animation frames. An empty array leaves the spinner area blank.
  /// </summary>
  public string[] Frames { get; set; } = DefaultFrames;
  /// <summary>
  /// Seconds between frame advances. Defaults to 0.08 seconds.
  /// </summary>
  public double Interval { get; set; } = 0.08;
  /// <summary>
  /// Foreground color for the title text.
  /// </summary>
  public string? Fg { get; set; }
  /// <summary>
  /// Background color.
  /// </summary>
  public string? Bg { get; set; }
  /// <summary>
  /// Color of the spinner character.
  /// </summary>
  public string? SpinnerColor { get; set; }
  /// <summary>
  /// True to advance the animation, false to show the completion text.
  /// </summary>
  public bool IsSpinning { get; set; } = true;
  /// <summary>
  /// Replacement when spinning stops. When omitted, the title follows a check mark.
  /// </summary>
  public string? CompletedText { get; set; }

  private double _elapsed;
  private int _frameIndex;

  /// <summary>
  /// Creates a running spinner with a default interval of 80 milliseconds.
  /// </summary>
  /// <param name="renderer">Host for focus and frame requests, or null for standalone rendering.</param>
  public SpinnerRenderable(CliRenderer? renderer) : base(renderer)
  {
  }

  /// <inheritdoc />
  protected override void RenderSelf(RenderBuffer buffer, double deltaTime)
  {
    int x = ScreenX, y = ScreenY, w = ComputedWidth, h = ComputedHeight;
    if (w <= 0 || h <= 0) return;

    var fg = Fg != null ? Rgba.FromCss(Fg) : Rgba.FromInts(255, 255, 255);
    var bg = Bg != null ? Rgba.FromCss(Bg) : Rgba.FromInts(0, 0, 0);
    var spinnerFg = SpinnerColor != null ? Rgba.FromCss(SpinnerColor) : Rgba.FromInts(88, 166, 255);

    buffer.FillRect(x, y, w, h, bg);

    if (!IsSpinning)
    {
      var done = CellBuffer.TruncateToCellWidth(CompletedText ?? $"✔ {Title}", w);
      buffer.DrawText(x, y, done, fg, bg);
      return;
    }

    if (Frames.Length == 0) return;
    if (_frameIndex < 0 || _frameIndex >= Frames.Length) _frameIndex = 0;

    _elapsed += deltaTime;
    if (_elapsed >= Interval)
    {
      _elapsed -= Interval;
      _frameIndex = (_frameIndex + 1) % Frames.Length;
    }

    var frame = Frames[_frameIndex];
    buffer.DrawText(x, y, frame, spinnerFg, bg);

    var title = Title;
    var frameWidth = CellBuffer.GetTextWidth(frame.AsSpan());
    var titleX = x + frameWidth + 1;
    var maxLen = w - frameWidth - 1;
    if (maxLen > 0 && title.Length > 0)
    {
      title = CellBuffer.TruncateToCellWidth(title, maxLen);
      buffer.DrawText(titleX, y, title, fg, bg);
    }
  }


}
