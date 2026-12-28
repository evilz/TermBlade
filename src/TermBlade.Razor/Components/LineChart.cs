using Microsoft.AspNetCore.Components;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// A line chart component that renders data using Braille characters for sub-cell resolution.
/// </summary>
public sealed class LineChart : RenderableComponentBase<LineChartRenderable>
{
  /// <summary>Series values.</summary>
  [Parameter] public IReadOnlyList<double> Data { get; set; } = [];
  /// <summary>Line stroke color.</summary>
  [Parameter] public string LineColor { get; set; } = "#58a6ff";
  /// <summary>Optional area fill color.</summary>
  [Parameter] public string? FillColor { get; set; }
  /// <summary>CSS color for labels/axis text.</summary>
  [Parameter] public string LabelColor { get; set; } = "#8b949e";
  /// <summary>CSS background color.</summary>
  [Parameter] public string? BackgroundColor { get; set; }
  /// <summary>Whether to show the Y-axis labels.</summary>
  [Parameter] public bool ShowYAxis { get; set; } = true;
  /// <summary>Whether to show the X-axis labels.</summary>
  [Parameter] public bool ShowXAxis { get; set; } = true;
  /// <summary>Optional chart title.</summary>
  [Parameter] public string? Title { get; set; }
  /// <summary>Optional minimum value for Y axis. If null, auto-scales.</summary>
  [Parameter] public double? MinValue { get; set; }
  /// <summary>Optional maximum value for Y axis. If null, auto-scales.</summary>
  [Parameter] public double? MaxValue { get; set; }
  /// <summary>Duration of the intro animation in seconds. 0 disables animation.</summary>
  [Parameter] public double AnimationDuration { get; set; }

  /// <inheritdoc />
  protected override LineChartRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(LineChartRenderable renderable)
  {
    renderable.Data = Data;
    renderable.LineColor = LineColor;
    renderable.FillColor = FillColor;
    renderable.LabelColor = LabelColor;
    renderable.BackgroundColor = BackgroundColor;
    renderable.ShowYAxis = ShowYAxis;
    renderable.ShowXAxis = ShowXAxis;
    renderable.Title = Title;
    renderable.MinValue = MinValue;
    renderable.MaxValue = MaxValue;
    renderable.AnimationDuration = AnimationDuration;
  }
}
