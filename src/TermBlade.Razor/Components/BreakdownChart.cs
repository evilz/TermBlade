using TermBlade.Core.Ansi;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Renders a proportional breakdown chart.
/// </summary>
public sealed class BreakdownChart : RenderableComponentBase<BreakdownChartRenderable>
{
  /// <summary>Values used to size the chart segments.</summary>
  [Parameter] public List<double> Data { get; set; } = [];
  /// <summary>Labels paired with data values in order.</summary>
  [Parameter] public List<string> Labels { get; set; } = [];

  /// <inheritdoc />
  protected override BreakdownChartRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(BreakdownChartRenderable renderable)
  {
    renderable.Data = Data;
    renderable.Labels = Labels;
  }
}
