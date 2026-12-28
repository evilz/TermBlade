using Microsoft.AspNetCore.Components;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// A doughnut chart component — a pie chart with a hollow center and optional center label.
/// </summary>
public sealed class DoughnutChart : RenderableComponentBase<DoughnutChartRenderable>
{
  /// <summary>Slice values, labels, and colors.</summary>
  [Parameter] public IReadOnlyList<PieSlice> Data { get; set; } = [];
  /// <summary>Whether to show percentage labels next to each slice.</summary>
  [Parameter] public bool ShowLabels { get; set; } = true;
  /// <summary>Whether to show percentage values inside/beside slices.</summary>
  [Parameter] public bool ShowPercentages { get; set; } = true;
  /// <summary>CSS color for label text.</summary>
  [Parameter] public string LabelColor { get; set; } = "#8b949e";
  /// <summary>CSS background color.</summary>
  [Parameter] public string? BackgroundColor { get; set; }
  /// <summary>Duration of the intro animation in seconds. 0 disables animation.</summary>
  [Parameter] public double AnimationDuration { get; set; }
  /// <summary>Palette of CSS colors used when slices don't specify their own color.</summary>
  [Parameter] public IReadOnlyList<string>? Palette { get; set; }
  /// <summary>Hollow center radius ratio.</summary>
  [Parameter] public double InnerRadius { get; set; } = 0.5;
  /// <summary>Text rendered in the center.</summary>
  [Parameter] public string? CenterLabel { get; set; }
  /// <summary>Text color used in the center of the doughnut.</summary>
  [Parameter] public string CenterLabelColor { get; set; } = "#c9d1d9";

  /// <inheritdoc />
  protected override DoughnutChartRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(DoughnutChartRenderable renderable)
  {
    renderable.Data = Data;
    renderable.ShowLabels = ShowLabels;
    renderable.ShowPercentages = ShowPercentages;
    renderable.LabelColor = LabelColor;
    renderable.BackgroundColor = BackgroundColor;
    renderable.AnimationDuration = AnimationDuration;
    renderable.InnerRadius = InnerRadius;
    renderable.CenterLabel = CenterLabel;
    renderable.CenterLabelColor = CenterLabelColor;
    if (Palette != null)
      renderable.Palette = Palette;
  }
}
