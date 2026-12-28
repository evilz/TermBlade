using TermBlade.Core.Ansi;
using TermBlade.Core.Buffer;
using TermBlade.Core.Rendering;

namespace TermBlade.Core.Console;

/// <summary>
/// Selects the corner where the log overlay appears.
/// </summary>
public enum OverlayPosition
{
  /// <summary>Anchor to the upper left corner.</summary>
  TopLeft,
  /// <summary>Anchor to the upper right corner.</summary>
  TopRight,
  /// <summary>Anchor to the lower left corner.</summary>
  BottomLeft,
  /// <summary>Anchor to the lower right corner.</summary>
  BottomRight
}

/// <summary>
/// Displays recent log messages over the terminal content.
/// </summary>
public class ConsoleOverlay : TermBlade.Core.Renderables.Renderable
{
  /// <summary>
  /// Selects the edge where the log overlay appears.
  /// </summary>
  public new OverlayPosition Position { get; set; } = OverlayPosition.BottomRight;
  /// <summary>
  /// Maximum number of messages retained for display.
  /// </summary>
  public int MaxLines { get; set; } = 10;
  /// <summary>
  /// Limits the horizontal extent of the log overlay in cells.
  /// </summary>
  public int MaxWidth { get; set; } = 60;

  private readonly List<string> _lines = new();

  /// <summary>
  /// Displays recent log messages over the terminal content.
  /// </summary>
  /// <param name="renderer">Host for focus and frame requests, or null for standalone rendering.</param>
  public ConsoleOverlay(TermBlade.Core.Rendering.CliRenderer? renderer) : base(renderer)
  {
    LayoutNode.Position = "absolute";
  }

  /// <summary>
  /// Appends a line to the overlay's message history.
  /// </summary>
  /// <param name="line">Line to process.</param>
  public void AddLine(string line)
  {
    _lines.Add(line);
    while (_lines.Count > MaxLines)
      _lines.RemoveAt(0);
    RequestRender();
  }

  /// <summary>
  /// Appends an informational message to the overlay.
  /// </summary>
  public void Log(string message) => AddLine($"[LOG] {message}");
  /// <summary>
  /// Appends a warning to the overlay.
  /// </summary>
  public void Warn(string message) => AddLine($"[WARN] {message}");
  /// <summary>
  /// Appends an error message to the overlay.
  /// </summary>
  public void Error(string message) => AddLine($"[ERR] {message}");

  /// <summary>
  /// Removes all log messages from the overlay.
  /// </summary>
  public void Clear()
  {
    _lines.Clear();
    RequestRender();
  }

  /// <inheritdoc />
  protected override void RenderSelf(RenderBuffer buffer, double deltaTime)
  {
    if (_lines.Count == 0) return;

    int h = _lines.Count;
    int w = Math.Min(MaxWidth, _lines.Select(l => CellBuffer.GetTextWidth(l.AsSpan())).DefaultIfEmpty(0).Max() + 2);
    int termW = buffer.Width;
    int termH = buffer.Height;

    int bx = Position switch
    {
      OverlayPosition.TopLeft or OverlayPosition.BottomLeft => 0,
      _ => termW - w
    };
    int by = Position switch
    {
      OverlayPosition.TopLeft or OverlayPosition.TopRight => 0,
      _ => termH - h
    };

    var bg = Rgba.FromInts(20, 20, 20);
    var fg = Rgba.FromInts(200, 200, 200);

    buffer.FillRect(bx, by, w, h, bg);
    for (int i = 0; i < h; i++)
    {
      var line = _lines[i];
      line = CellBuffer.TruncateToCellWidth(line, w - 1);
      buffer.DrawText(bx + 1, by + i, line, fg, bg);
    }
  }
}
