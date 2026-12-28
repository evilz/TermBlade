using TermBlade.Core.Ansi;
using TermBlade.Core.Buffer;
using TermBlade.Core.Rendering;

namespace TermBlade.Core.Renderables;

/// <summary>
/// A candlestick chart renderable for displaying financial OHLC data.
/// Each candle shows Open, High, Low, Close values with color-coded bodies.
/// </summary>
public class CandlestickChartRenderable : Renderable
{
  /// <summary>OHLC data points to display.</summary>
  public IReadOnlyList<CandlestickPoint> Data { get; set; } = [];

  /// <summary>CSS color for bullish (close &gt;= open) candles.</summary>
  public string BullColor { get; set; } = "#3fb950";

  /// <summary>CSS color for bearish (close is less than open) candles.</summary>
  public string BearColor { get; set; } = "#f85149";

  /// <summary>CSS color for labels/axis text.</summary>
  public string LabelColor { get; set; } = "#8b949e";

  /// <summary>CSS background color.</summary>
  public string? BackgroundColor { get; set; }

  /// <summary>Whether to show Y-axis labels.</summary>
  public bool ShowYAxis { get; set; } = true;

  /// <summary>Whether to show X-axis labels.</summary>
  public bool ShowXAxis { get; set; } = true;

  /// <summary>Width of each candle in terminal columns (must be odd for centered wick).</summary>
  public int CandleWidth { get; set; } = 3;

  /// <summary>Gap between candles in terminal columns.</summary>
  public int CandleGap { get; set; } = 1;

  /// <summary>Optional minimum Y value. Auto-scales if null.</summary>
  public double? MinValue { get; set; }

  /// <summary>Optional maximum Y value. Auto-scales if null.</summary>
  public double? MaxValue { get; set; }

  /// <summary>Duration of the intro animation in seconds. 0 disables animation.</summary>
  public double AnimationDuration { get; set; }

  private ChartAnimation _animation = new();

  /// <summary>
  /// Creates a chart that can draw into a standalone buffer or a live terminal.
  /// </summary>
  /// <param name="renderer">Host for focus and frame requests, or null for standalone rendering.</param>
  public CandlestickChartRenderable(CliRenderer? renderer) : base(renderer) { }

  /// <inheritdoc />
  protected override void RenderSelf(RenderBuffer buffer, double deltaTime)
  {
    if (ComputedWidth <= 0 || ComputedHeight <= 0 || Data.Count == 0) return;
    using var clip = new ChartClip(buffer, this);
    DrawChart(buffer, _animation.Advance(this, AnimationDuration, deltaTime));
  }

  private void DrawChart(RenderBuffer buffer, double progress)
  {
    int x = ScreenX, w = ComputedWidth, h = ComputedHeight;

    var bullFg = Rgba.FromCss(BullColor);
    var bearFg = Rgba.FromCss(BearColor);
    var labelFg = Rgba.FromCss(LabelColor);
    var bg = BackgroundColor != null ? Rgba.FromCss(BackgroundColor) : Rgba.FromInts(0, 0, 0, 0);

    if (CandleWidth <= 0 || CandleGap < 0 || CandleWidth > w || CandleGap > w) return;
    var bounds = Prices();
    if (!bounds.HasData) return;

    // Layout
    int yAxisWidth = ShowYAxis ? 8 : 0;
    int xAxisHeight = ShowXAxis ? 1 : 0;
    int chartX = x + yAxisWidth;
    int chartW = w - yAxisWidth;
    int chartH = h - xAxisHeight;
    if (chartW <= 0 || chartH <= 0) return;

    // How many candles fit
    int totalCandleWidth = CandleWidth + CandleGap;
    int maxVisibleCandles = Math.Min(Data.Count, chartW / Math.Max(1, totalCandleWidth));

    if (maxVisibleCandles == 0) return;
    int visibleCandles = Math.Max(1, (int)(maxVisibleCandles * progress));
    int startIdx = Math.Max(0, Data.Count - visibleCandles);

    for (int i = 0; i < visibleCandles; i++)
    {
      var candle = Data[startIdx + i];
      if (!Valid(candle)) continue;
      var color = candle.Close >= candle.Open ? bullFg : bearFg;
      PaintCandle(buffer, candle, chartX + i * totalCandleWidth, chartH, bounds, color, bg);
    }

    PaintAxes(buffer, bounds, visibleCandles, chartX, chartH, labelFg, bg);
  }

  private void PaintAxes(RenderBuffer buffer, ChartRange bounds, int visibleCandles,
      int chartX, int chartH, Rgba labelFg, Rgba bg)
  {
    int x = ScreenX, w = ComputedWidth, chartY = ScreenY;
    int chartW = x + w - chartX;
    int totalCandleWidth = CandleWidth + CandleGap;
    int startIdx = Data.Count - visibleCandles;
    // Y-axis labels
    if (ShowYAxis)
    {
      int labelCount = Math.Min(chartH, 8);
      for (int i = 0; i < labelCount; i++)
      {
        double ratio = labelCount == 1 ? 0 : (double)i / (labelCount - 1);
        double val = bounds.Label(ratio);
        string label = FormatPrice(val).PadLeft(chartX - x - 1);
        int ly = chartY + (int)(ratio * (chartH - 1));
        buffer.DrawText(x, ly, label, labelFg, bg);
      }
    }

    // X-axis labels
    if (ShowXAxis)
    {
      int labelY = chartY + chartH;
      int maxLabels = chartW / 10;
      int labelCount = visibleCandles == 1 ? 1 : Math.Clamp(maxLabels, 2, visibleCandles);
      for (int i = 0; i < labelCount; i++)
      {
        double ratio = labelCount == 1 ? 0 : (double)i / (labelCount - 1);
        int dataIdx = startIdx + (int)(ratio * (visibleCandles - 1));
        dataIdx = Math.Clamp(dataIdx, 0, Data.Count - 1);
        var candle = Data[dataIdx];
        string label = candle.Label ?? (dataIdx + 1).ToString();
        int lx = chartX + (int)(ratio * (visibleCandles - 1)) * totalCandleWidth;
        lx = Math.Min(lx, x + w - CellBuffer.GetTextWidth(label.AsSpan()));
        buffer.DrawText(lx, labelY, label, labelFg, bg);
      }
    }
  }

  private static bool Valid(CandlestickPoint candle) =>
      double.IsFinite(candle.High) && double.IsFinite(candle.Low) &&
      double.IsFinite(candle.Open) && double.IsFinite(candle.Close);

  private ChartRange Prices()
  {
    var bounds = ChartRange.Empty;
    for (int i = 0; i < Data.Count; i++)
      if (Valid(Data[i])) bounds = bounds.Include(Data[i].Low).Include(Data[i].High);
    if (!bounds.HasData) return bounds;
    double low = MinValue is double min && double.IsFinite(min) ? min : bounds.Low;
    double high = MaxValue is double max && double.IsFinite(max) ? max : bounds.High;
    if (high < low) (low, high) = (high, low);
    double padding = high - low < 0.0001 ? 0.02 : high * 0.02 - low * 0.02;
    return new(Math.Max(double.MinValue, low - padding), Math.Min(double.MaxValue, high + padding));
  }

  private void PaintCandle(RenderBuffer buffer, CandlestickPoint candle, int x, int height,
      ChartRange bounds, Rgba color, Rgba background)
  {
    int wick = x + CandleWidth / 2;
    int open = bounds.Row(candle.Open, height);
    int close = bounds.Row(candle.Close, height);
    int top = Math.Min(open, close), bottom = Math.Max(open, close);
    for (int row = bounds.Row(candle.High, height); row < top; row++)
      buffer.SetCell(wick, ScreenY + row, '│', color, background);
    for (int row = top; row <= bottom; row++)
      for (int col = 0; col < CandleWidth; col++)
        buffer.SetCell(x + col, ScreenY + row, top == bottom ? '─' : '█', color, background);
    for (int row = bottom + 1; row <= bounds.Row(candle.Low, height); row++)
      buffer.SetCell(wick, ScreenY + row, '│', color, background);
  }

  private static string FormatPrice(double value)
  {
    return Math.Abs(value) >= 1000 ? value.ToString("F0")
         : value.ToString("F2");
  }
}

/// <summary>
/// Represents a single candlestick (OHLC) data point.
/// </summary>
/// <param name="Open">Opening price.</param>
/// <param name="High">Highest price for this interval.</param>
/// <param name="Low">Lowest price for this interval.</param>
/// <param name="Close">Closing price.</param>
/// <param name="Label">Horizontal axis label, or null to use the sample number.</param>
public readonly record struct CandlestickPoint(
    double Open,
    double High,
    double Low,
    double Close,
    string? Label = null);
