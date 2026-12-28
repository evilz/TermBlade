using Microsoft.AspNetCore.Components;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// A time-series line chart component for plotting timestamped data points.
/// </summary>
public sealed class TimeSeriesLineChart : RenderableComponentBase<TimeSeriesLineChartRenderable>
{
  /// <summary>Timestamped series values.</summary>
  [Parameter] public IReadOnlyList<TimeSeriesPoint> Data { get; set; } = [];
  /// <summary>Line stroke color.</summary>
  [Parameter] public string LineColor { get; set; } = "#58a6ff";
  /// <summary>CSS color for the area fill below the line.</summary>
  [Parameter] public string? FillColor { get; set; }
  /// <summary>CSS color for labels/axis text.</summary>
  [Parameter] public string LabelColor { get; set; } = "#8b949e";
  /// <summary>CSS background color.</summary>
  [Parameter] public string? BackgroundColor { get; set; }
  /// <summary>Whether to show Y-axis labels.</summary>
  [Parameter] public bool ShowYAxis { get; set; } = true;
  /// <summary>Whether to show X-axis time labels.</summary>
  [Parameter] public bool ShowXAxis { get; set; } = true;
  /// <summary>Optional title displayed at the top-left.</summary>
  [Parameter] public string? Title { get; set; }
  /// <summary>Date/time label format.</summary>
  [Parameter] public string TimeFormat { get; set; } = "HH:mm";
  /// <summary>Optional minimum Y value. Auto-scales if null.</summary>
  [Parameter] public double? MinValue { get; set; }
  /// <summary>Optional maximum Y value. Auto-scales if null.</summary>
  [Parameter] public double? MaxValue { get; set; }
  /// <summary>Duration of the intro animation in seconds. 0 disables animation.</summary>
  [Parameter] public double AnimationDuration { get; set; }

  /// <inheritdoc />
  protected override TimeSeriesLineChartRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(TimeSeriesLineChartRenderable renderable)
  {
    renderable.Data = Data;
    renderable.LineColor = LineColor;
    renderable.FillColor = FillColor;
    renderable.LabelColor = LabelColor;
    renderable.BackgroundColor = BackgroundColor;
    renderable.ShowYAxis = ShowYAxis;
    renderable.ShowXAxis = ShowXAxis;
    renderable.Title = Title;
    renderable.TimeFormat = TimeFormat;
    renderable.MinValue = MinValue;
    renderable.MaxValue = MaxValue;
    renderable.AnimationDuration = AnimationDuration;
  }
}
