using Microsoft.AspNetCore.Components;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// A pie chart component displaying proportional slices with optional animation.
/// </summary>
public sealed class PieChart : RenderableComponentBase<PieChartRenderable>
{
  /// <summary>Slice values, labels, and colors.</summary>
  [Parameter] public IReadOnlyList<PieSlice> Data { get; set; } = [];
  /// <summary>Show the label beside each slice.</summary>
  [Parameter] public bool ShowLabels { get; set; } = true;
  /// <summary>Include percentage values in the legend.</summary>
  [Parameter] public bool ShowPercentages { get; set; } = true;
  /// <summary>Foreground color for the legend.</summary>
  [Parameter] public string LabelColor { get; set; } = "#8b949e";
  /// <summary>Color used to fill the component bounds.</summary>
  [Parameter] public string? BackgroundColor { get; set; }
  /// <summary>Duration of sweep animation.</summary>
  [Parameter] public double AnimationDuration { get; set; }
  /// <summary>Fallback colors for slices without an explicit color.</summary>
  [Parameter] public IReadOnlyList<string>? Palette { get; set; }

  /// <inheritdoc />
  protected override PieChartRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(PieChartRenderable renderable)
  {
    renderable.Data = Data;
    renderable.ShowLabels = ShowLabels;
    renderable.ShowPercentages = ShowPercentages;
    renderable.LabelColor = LabelColor;
    renderable.BackgroundColor = BackgroundColor;
    renderable.AnimationDuration = AnimationDuration;
    if (Palette != null)
      renderable.Palette = Palette;
  }
}
