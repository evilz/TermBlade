using Microsoft.AspNetCore.Components;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// A candlestick chart component for displaying financial OHLC data.
/// </summary>
public sealed class CandlestickChart : RenderableComponentBase<CandlestickChartRenderable>
{
  /// <summary>OHLC data points.</summary>
  [Parameter] public IReadOnlyList<CandlestickPoint> Data { get; set; } = [];
  /// <summary>Color for rising candles.</summary>
  [Parameter] public string BullColor { get; set; } = "#3fb950";
  /// <summary>Color for falling candles.</summary>
  [Parameter] public string BearColor { get; set; } = "#f85149";
  /// <summary>CSS color for labels/axis text.</summary>
  [Parameter] public string LabelColor { get; set; } = "#8b949e";
  /// <summary>CSS background color.</summary>
  [Parameter] public string? BackgroundColor { get; set; }
  /// <summary>Whether to show Y-axis labels.</summary>
  [Parameter] public bool ShowYAxis { get; set; } = true;
  /// <summary>Whether to show X-axis labels.</summary>
  [Parameter] public bool ShowXAxis { get; set; } = true;
  /// <summary>Width of each candle in terminal columns (must be odd for centered wick).</summary>
  [Parameter] public int CandleWidth { get; set; } = 3;
  /// <summary>Gap between candles in terminal columns.</summary>
  [Parameter] public int CandleGap { get; set; } = 1;
  /// <summary>Optional minimum Y value. Auto-scales if null.</summary>
  [Parameter] public double? MinValue { get; set; }
  /// <summary>Optional maximum Y value. Auto-scales if null.</summary>
  [Parameter] public double? MaxValue { get; set; }
  /// <summary>Duration of the intro animation in seconds. 0 disables animation.</summary>
  [Parameter] public double AnimationDuration { get; set; }

  /// <inheritdoc />
  protected override CandlestickChartRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(CandlestickChartRenderable renderable)
  {
    renderable.Data = Data;
    renderable.BullColor = BullColor;
    renderable.BearColor = BearColor;
    renderable.LabelColor = LabelColor;
    renderable.BackgroundColor = BackgroundColor;
    renderable.ShowYAxis = ShowYAxis;
    renderable.ShowXAxis = ShowXAxis;
    renderable.CandleWidth = CandleWidth;
    renderable.CandleGap = CandleGap;
    renderable.MinValue = MinValue;
    renderable.MaxValue = MaxValue;
    renderable.AnimationDuration = AnimationDuration;
  }
}
