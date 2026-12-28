using TermBlade.Core.Rendering;

namespace TermBlade.Core.Renderables;

/// <summary>
/// A line chart renderable that draws data points connected by lines
/// using Braille characters for sub-cell resolution.
/// </summary>
public class LineChartRenderable : Renderable
{
  /// <summary>Data values (Y axis) to plot.</summary>
  public IReadOnlyList<double> Data { get; set; } = [];

  /// <summary>CSS color for the line.</summary>
  public string LineColor { get; set; } = "#58a6ff";

  /// <summary>CSS color for the area fill below the line.</summary>
  public string? FillColor { get; set; }

  /// <summary>CSS color for labels/axis text.</summary>
  public string LabelColor { get; set; } = "#8b949e";

  /// <summary>CSS background color.</summary>
  public string? BackgroundColor { get; set; }

  /// <summary>Whether to show the Y-axis labels.</summary>
  public bool ShowYAxis { get; set; } = true;

  /// <summary>Whether to show the X-axis labels.</summary>
  public bool ShowXAxis { get; set; } = true;

  /// <summary>Optional title displayed at the top-left.</summary>
  public string? Title { get; set; }

  /// <summary>Optional minimum value for Y axis. If null, auto-scales.</summary>
  public double? MinValue { get; set; }

  /// <summary>Optional maximum value for Y axis. If null, auto-scales.</summary>
  public double? MaxValue { get; set; }

  /// <summary>Duration of the intro animation in seconds. 0 disables animation.</summary>
  public double AnimationDuration { get; set; }

  private readonly LinePlot _plot = new();

  /// <summary>
  /// Creates a chart that can draw into a standalone buffer or a live terminal.
  /// </summary>
  /// <param name="renderer">Host for focus and frame requests, or null for standalone rendering.</param>
  public LineChartRenderable(CliRenderer? renderer) : base(renderer) { }

  /// <inheritdoc />
  protected override void RenderSelf(RenderBuffer buffer, double deltaTime)
  {
    var style = new LinePlot.Style(LineColor, FillColor, LabelColor, BackgroundColor, Title,
        ShowXAxis, ShowYAxis, MinValue, MaxValue, AnimationDuration);
    _plot.Draw(this, buffer, new LineSeries(Data), style, deltaTime);
  }
}
