using Microsoft.AspNetCore.Components;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// A heat map component that displays a 2D grid of values as colored cells.
/// </summary>
public sealed class HeatMap : RenderableComponentBase<HeatMapRenderable>
{
  /// <summary>Matrix values.</summary>
  [Parameter] public IReadOnlyList<IReadOnlyList<double>> Data { get; set; } = [];
  /// <summary>Optional column labels.</summary>
  [Parameter] public IReadOnlyList<string>? ColumnLabels { get; set; }
  /// <summary>Optional row labels.</summary>
  [Parameter] public IReadOnlyList<string>? RowLabels { get; set; }
  /// <summary>Color for low values. CSS color string.</summary>
  [Parameter] public string LowColor { get; set; } = "#0d1117";
  /// <summary>Color for high values. CSS color string.</summary>
  [Parameter] public string HighColor { get; set; } = "#58a6ff";
  /// <summary>Optional mid-point color for three-stop gradient.</summary>
  [Parameter] public string? MidColor { get; set; }
  /// <summary>CSS color for labels.</summary>
  [Parameter] public string LabelColor { get; set; } = "#8b949e";
  /// <summary>CSS background color.</summary>
  [Parameter] public string? BackgroundColor { get; set; }
  /// <summary>Whether to show values inside cells.</summary>
  [Parameter] public bool ShowValues { get; set; }
  /// <summary>Width of each heat map cell in terminal columns.</summary>
  [Parameter] public int CellWidth { get; set; } = 4;
  /// <summary>Height of each heat map cell in terminal rows.</summary>
  [Parameter] public int CellHeight { get; set; } = 1;
  /// <summary>Optional minimum value. Auto-scales if null.</summary>
  [Parameter] public double? MinValue { get; set; }
  /// <summary>Optional maximum value. Auto-scales if null.</summary>
  [Parameter] public double? MaxValue { get; set; }
  /// <summary>Duration of the intro animation in seconds. 0 disables animation.</summary>
  [Parameter] public double AnimationDuration { get; set; }

  /// <inheritdoc />
  protected override HeatMapRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(HeatMapRenderable renderable)
  {
    renderable.Data = Data;
    renderable.ColumnLabels = ColumnLabels;
    renderable.RowLabels = RowLabels;
    renderable.LowColor = LowColor;
    renderable.HighColor = HighColor;
    renderable.MidColor = MidColor;
    renderable.LabelColor = LabelColor;
    renderable.BackgroundColor = BackgroundColor;
    renderable.ShowValues = ShowValues;
    renderable.CellWidth = CellWidth;
    renderable.CellHeight = CellHeight;
    renderable.MinValue = MinValue;
    renderable.MaxValue = MaxValue;
    renderable.AnimationDuration = AnimationDuration;
  }
}
