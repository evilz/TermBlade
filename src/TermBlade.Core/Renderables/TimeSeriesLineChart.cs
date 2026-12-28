using TermBlade.Core.Rendering;

namespace TermBlade.Core.Renderables;

/// <summary>
/// A time-series line chart that plots timestamped data points.
/// Supports auto-scrolling and time-based X-axis labels.
/// </summary>
public class TimeSeriesLineChartRenderable : Renderable
{
  /// <summary>Time-series data points as (timestamp, value) pairs.</summary>
  public IReadOnlyList<TimeSeriesPoint> Data { get; set; } = [];

  /// <summary>CSS color for the line.</summary>
  public string LineColor { get; set; } = "#58a6ff";

  /// <summary>CSS color for the area fill below the line.</summary>
  public string? FillColor { get; set; }

  /// <summary>CSS color for labels/axis text.</summary>
  public string LabelColor { get; set; } = "#8b949e";

  /// <summary>CSS background color.</summary>
  public string? BackgroundColor { get; set; }

  /// <summary>Whether to show Y-axis labels.</summary>
  public bool ShowYAxis { get; set; } = true;

  /// <summary>Whether to show X-axis time labels.</summary>
  public bool ShowXAxis { get; set; } = true;

  /// <summary>Optional title displayed at the top-left.</summary>
  public string? Title { get; set; }

  /// <summary>Time format for X-axis labels. Defaults to "HH:mm".</summary>
  public string TimeFormat { get; set; } = "HH:mm";

  /// <summary>Optional minimum Y value. Auto-scales if null.</summary>
  public double? MinValue { get; set; }

  /// <summary>Optional maximum Y value. Auto-scales if null.</summary>
  public double? MaxValue { get; set; }

  /// <summary>Duration of the intro animation in seconds. 0 disables animation.</summary>
  public double AnimationDuration { get; set; }

  private readonly LinePlot _plot = new();

  /// <summary>
  /// Creates a chart that can draw into a standalone buffer or a live terminal.
  /// </summary>
  /// <param name="renderer">Host for focus and frame requests, or null for standalone rendering.</param>
  public TimeSeriesLineChartRenderable(CliRenderer? renderer) : base(renderer) { }

  /// <inheritdoc />
  protected override void RenderSelf(RenderBuffer buffer, double deltaTime)
  {
    var style = new LinePlot.Style(LineColor, FillColor, LabelColor, BackgroundColor, Title,
        ShowXAxis, ShowYAxis, MinValue, MaxValue, AnimationDuration);
    _plot.Draw(this, buffer, new LineSeries(Data, TimeFormat), style, deltaTime);
  }
}

/// <summary>
/// Represents a single data point in a time series.
/// </summary>
/// <param name="Time">Timestamp used to space successive samples.</param>
/// <param name="Value">Vertical coordinate. Nonfinite values interrupt the line.</param>
public readonly record struct TimeSeriesPoint(DateTimeOffset Time, double Value);
