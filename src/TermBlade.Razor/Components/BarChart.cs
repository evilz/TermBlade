using Microsoft.AspNetCore.Components;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// A bar chart component supporting vertical/horizontal bars and sparkline mode.
/// </summary>
public sealed class BarChart : RenderableComponentBase<BarChartRenderable>
{
  /// <summary>Numeric values to chart.</summary>
  [Parameter] public IReadOnlyList<double> Data { get; set; } = [];
  /// <summary>Optional labels for bars.</summary>
  [Parameter] public IReadOnlyList<string>? Labels { get; set; }
  /// <summary>Vertical or horizontal layout.</summary>
  [Parameter] public string Orientation { get; set; } = "vertical";
  /// <summary>Compact sparkline rendering mode.</summary>
  [Parameter] public bool Sparkline { get; set; }
  /// <summary>Primary bar color.</summary>
  [Parameter] public string BarColor { get; set; } = "#58a6ff";
  /// <summary>CSS color for labels and axis text.</summary>
  [Parameter] public string LabelColor { get; set; } = "#8b949e";
  /// <summary>CSS background color.</summary>
  [Parameter] public string? BackgroundColor { get; set; }
  /// <summary>Gap between bars in non-sparkline mode (in cells).</summary>
  [Parameter] public int BarGap { get; set; } = 1;
  /// <summary>Width of each bar in non-sparkline mode (in cells).</summary>
  [Parameter] public int BarWidth { get; set; } = 3;
  /// <summary>Optional maximum value for the axis. If null, auto-scales to data max.</summary>
  [Parameter] public double? MaxValue { get; set; }
  /// <summary>Duration of the intro animation in seconds. 0 disables animation.</summary>
  [Parameter] public double AnimationDuration { get; set; }

  /// <inheritdoc />
  protected override BarChartRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(BarChartRenderable renderable)
  {
    renderable.Data = Data;
    renderable.Labels = Labels;
    renderable.Orientation = Orientation;
    renderable.Sparkline = Sparkline;
    renderable.BarColor = BarColor;
    renderable.LabelColor = LabelColor;
    renderable.BackgroundColor = BackgroundColor;
    renderable.BarGap = BarGap;
    renderable.BarWidth = BarWidth;
    renderable.MaxValue = MaxValue;
    renderable.AnimationDuration = AnimationDuration;
  }
}
