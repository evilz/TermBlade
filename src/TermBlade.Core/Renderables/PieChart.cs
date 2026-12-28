using TermBlade.Core.Ansi;
using TermBlade.Core.Buffer;
using TermBlade.Core.Rendering;

namespace TermBlade.Core.Renderables;

/// <summary>
/// Data point for pie and doughnut charts.
/// </summary>
/// <param name="Value">Relative weight. Nonpositive and nonfinite weights occupy no arc.</param>
/// <param name="Label">Legend text, or null for a numbered label.</param>
/// <param name="Color">Slice color, or null to use the palette.</param>
public readonly record struct PieSlice(double Value, string? Label = null, string? Color = null);

/// <summary>
/// A pie chart renderable that draws proportional slices in a circle
/// using Unicode block characters. Supports an optional intro animation
/// that sweeps slices in over time.
/// </summary>
public class PieChartRenderable : Renderable
{
  /// <summary>Slices to display.</summary>
  public IReadOnlyList<PieSlice> Data { get; set; } = [];

  /// <summary>Whether to show percentage labels next to each slice.</summary>
  public bool ShowLabels { get; set; } = true;

  /// <summary>Whether to show percentage values inside/beside slices.</summary>
  public bool ShowPercentages { get; set; } = true;

  /// <summary>CSS color for label text.</summary>
  public string LabelColor { get; set; } = "#8b949e";

  /// <summary>CSS background color.</summary>
  public string? BackgroundColor { get; set; }

  /// <summary>Duration of the intro animation in seconds. 0 disables animation.</summary>
  public double AnimationDuration { get; set; }

  /// <summary>Palette of CSS colors used when slices don't specify their own color.</summary>
  public IReadOnlyList<string> Palette { get; set; } =
    ["#58a6ff", "#3fb950", "#f0883e", "#f85149", "#bc8cff", "#79c0ff", "#d2a8ff", "#56d364"];

  private static readonly IReadOnlyList<string> DefaultPalette =
    ["#58a6ff", "#3fb950", "#f0883e", "#f85149", "#bc8cff", "#79c0ff", "#d2a8ff", "#56d364"];

  /// <summary>Inner radius ratio (0 = full pie, &gt;0 = doughnut). Subclasses override.</summary>
  protected virtual double InnerRadiusRatio => 0;

  private ChartAnimation _animation = new();

  /// <summary>
  /// Creates a chart that can draw into a standalone buffer or a live terminal.
  /// </summary>
  /// <param name="renderer">Host for focus and frame requests, or null for standalone rendering.</param>
  public PieChartRenderable(CliRenderer? renderer) : base(renderer) { }

  /// <inheritdoc />
  protected override void RenderSelf(RenderBuffer buffer, double deltaTime)
  {
    if (ComputedWidth <= 0 || ComputedHeight <= 0 || Data.Count == 0) return;
    using var clip = new ChartClip(buffer, this);
    DrawChart(buffer, _animation.Advance(this, AnimationDuration, deltaTime));
  }

  private void DrawChart(RenderBuffer buffer, double progress)
  {
    int w = ComputedWidth, h = ComputedHeight;

    var bg = BackgroundColor != null ? Rgba.FromCss(BackgroundColor) : Rgba.FromInts(0, 0, 0, 0);
    var labelFg = Rgba.FromCss(LabelColor);

    double scale = 0;
    for (int i = 0; i < Data.Count; i++) scale = Math.Max(scale, Weight(i));
    if (scale <= 0) return;
    double total = 0;
    for (int i = 0; i < Data.Count; i++) total += Weight(i) / scale;

    // Reserve space for legends on the right
    int legendWidth = 0;
    if (ShowLabels)
      legendWidth = GetLegendWidth();

    int chartW = w - legendWidth;
    if (chartW <= 0) chartW = w;

    // Half-block rendering: each terminal cell represents 2 vertical sub-pixels.
    // Because terminal cells are roughly 2:1 (height ≈ 2× width), each sub-pixel
    // is approximately square, so equal radii in sub-pixel space produce a circle.
    int subH = h * 2;
    double maxRx = (chartW - 1) / 2.0;
    double maxRy = (subH - 1) / 2.0;
    double radius = Math.Min(maxRx, maxRy);
    if (radius < 1) return;

    double cxLocal = chartW / 2.0;
    double cyLocal = subH / 2.0;

    PrepareSlices(progress, scale, total);
    PaintSlices(buffer, chartW, cxLocal, cyLocal, radius, bg);
    if (ShowLabels && chartW < w) PaintLegend(buffer, chartW, scale, total, labelFg, bg);
  }

  private void PrepareSlices(double progress, double scale, double total)
  {
    // Build slice angles
    if (_angles.Length <= Data.Count) _angles = new double[Data.Count + 1];
    var angles = _angles;
    angles[0] = -Math.PI / 2; // start at top
    for (int i = 0; i < Data.Count; i++)
    {
      double fraction = Weight(i) / scale / total;
      angles[i + 1] = angles[i] + fraction * 2 * Math.PI * progress;
    }

    // Resolve colors
    if (_colors.Length < Data.Count) _colors = new Rgba[Data.Count];
    var colors = _colors;
    var palette = Palette.Count > 0 ? Palette : DefaultPalette;
    for (int i = 0; i < Data.Count; i++)
    {
      var css = Data[i].Color ?? palette[i % palette.Count];
      colors[i] = Rgba.FromCss(css);
    }
  }

  private void PaintSlices(RenderBuffer buffer, int chartW, double cxLocal, double cyLocal, double radius, Rgba bg)
  {
    int x = ScreenX, y = ScreenY, h = ComputedHeight;
    // Render cells using half-block characters for smooth edges
    for (int row = 0; row < h; row++)
    {
      int topSy = row * 2;
      int botSy = row * 2 + 1;

      for (int col = 0; col < chartW; col++)
      {
        int topSlice = SliceAt(col - cxLocal, topSy - cyLocal, radius);
        int botSlice = SliceAt(col - cxLocal, botSy - cyLocal, radius);

        if (topSlice < 0 && botSlice < 0)
          continue;

        if (topSlice >= 0 && botSlice >= 0 && topSlice == botSlice)
        {
          buffer.SetCell(x + col, y + row, '█', _colors[topSlice], bg);
        }
        else if (topSlice >= 0 && botSlice >= 0)
        {
          buffer.SetCell(x + col, y + row, '▀', _colors[topSlice], _colors[botSlice]);
        }
        else if (topSlice >= 0)
        {
          buffer.SetCell(x + col, y + row, '▀', _colors[topSlice], bg);
        }
        else
        {
          buffer.SetCell(x + col, y + row, '▄', _colors[botSlice], bg);
        }
      }
    }
  }

  private void PaintLegend(RenderBuffer buffer, int chartW, double scale, double total, Rgba labelFg, Rgba bg)
  {
    int x = ScreenX, y = ScreenY, w = ComputedWidth, h = ComputedHeight;
    int legendX = x + chartW + 1;
    int legendY = y + Math.Max(0, (h - Data.Count) / 2);
    for (int i = 0; i < Data.Count && legendY + i < y + h; i++)
    {
      double pct = Weight(i) / scale / total * 100;
      string label = GetLegendLabel(i);
      string line = ShowPercentages ? $"■ {label} {pct:F1}%" : $"■ {label}";

      line = CellBuffer.TruncateToCellWidth(line, x + w - legendX);

      if (line.Length > 0)
      {
        // Draw the colored square
        buffer.SetCell(legendX, legendY + i, '■', _colors[i], bg);
        // Draw the text
        if (line.Length > 2)
          buffer.DrawText(legendX + 2, legendY + i, line[2..], labelFg, bg);
      }
    }
  }

  private double[] _angles = [];
  private Rgba[] _colors = [];

  private double Weight(int index) => double.IsFinite(Data[index].Value) ? Math.Max(0, Data[index].Value) : 0;

  private int SliceAt(double x, double y, double radius)
  {
    double distance = Math.Sqrt(x * x + y * y) / radius;
    if (distance > 1 || distance < InnerRadiusRatio) return -1;
    double angle = Math.Atan2(y, x);
    if (angle < _angles[0]) angle += 2 * Math.PI;
    for (int i = 0; i < Data.Count; i++)
      if (angle < _angles[i + 1]) return i;
    return -1;
  }

  /// <summary>Measures the columns reserved for legend entries.</summary>
  protected int GetLegendWidth()
  {
    int legendWidth = 0;
    for (int i = 0; i < Data.Count; i++)
    {
      int len = CellBuffer.GetTextWidth(GetLegendLabel(i).AsSpan()) + (ShowPercentages ? 8 : 2); // "■ Label 12.3%"
      if (len > legendWidth) legendWidth = len;
    }
    return legendWidth > 0 ? legendWidth + 2 : 0; // gap
  }

  /// <summary>Returns the slice label or its one-based fallback name.</summary>
  protected string GetLegendLabel(int index) => Data[index].Label ?? $"Slice {index + 1}";
}
