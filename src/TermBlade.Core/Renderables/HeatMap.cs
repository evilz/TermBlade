using TermBlade.Core.Ansi;
using TermBlade.Core.Buffer;
using TermBlade.Core.Rendering;

namespace TermBlade.Core.Renderables;

/// <summary>
/// A heat map renderable that displays a 2D grid of values as colored cells.
/// Values are mapped to colors using a configurable color gradient.
/// </summary>
public class HeatMapRenderable : Renderable
{
  /// <summary>2D data array [rows][columns]. Each value is mapped to a color.</summary>
  public IReadOnlyList<IReadOnlyList<double>> Data { get; set; } = [];

  /// <summary>Optional column labels displayed at the top.</summary>
  public IReadOnlyList<string>? ColumnLabels { get; set; }

  /// <summary>Optional row labels displayed on the left.</summary>
  public IReadOnlyList<string>? RowLabels { get; set; }

  /// <summary>Color for low values. CSS color string.</summary>
  public string LowColor { get; set; } = "#0d1117";

  /// <summary>Color for high values. CSS color string.</summary>
  public string HighColor { get; set; } = "#58a6ff";

  /// <summary>Optional mid-point color for three-stop gradient.</summary>
  public string? MidColor { get; set; }

  /// <summary>CSS color for labels.</summary>
  public string LabelColor { get; set; } = "#8b949e";

  /// <summary>CSS background color.</summary>
  public string? BackgroundColor { get; set; }

  /// <summary>Whether to show values inside cells.</summary>
  public bool ShowValues { get; set; }

  /// <summary>Width of each heat map cell in terminal columns.</summary>
  public int CellWidth { get; set; } = 4;

  /// <summary>Height of each heat map cell in terminal rows.</summary>
  public int CellHeight { get; set; } = 1;

  /// <summary>Optional minimum value. Auto-scales if null.</summary>
  public double? MinValue { get; set; }

  /// <summary>Optional maximum value. Auto-scales if null.</summary>
  public double? MaxValue { get; set; }

  /// <summary>Duration of the intro animation in seconds. 0 disables animation.</summary>
  public double AnimationDuration { get; set; }

  private ChartAnimation _animation = new();

  /// <summary>
  /// Creates a chart that can draw into a standalone buffer or a live terminal.
  /// </summary>
  /// <param name="renderer">Host for focus and frame requests, or null for standalone rendering.</param>
  public HeatMapRenderable(CliRenderer? renderer) : base(renderer) { }

  /// <inheritdoc />
  protected override void RenderSelf(RenderBuffer buffer, double deltaTime)
  {
    if (ComputedWidth <= 0 || ComputedHeight <= 0 || Data.Count == 0) return;
    using var clip = new ChartClip(buffer, this);
    DrawChart(buffer, _animation.Advance(this, AnimationDuration, deltaTime));
  }

  private void DrawChart(RenderBuffer buffer, double progress)
  {
    int x = ScreenX, y = ScreenY, w = ComputedWidth, h = ComputedHeight;

    var labelFg = Rgba.FromCss(LabelColor);
    var bg = BackgroundColor != null ? Rgba.FromCss(BackgroundColor) : Rgba.FromInts(0, 0, 0, 0);

    // Parse gradient colors
    var lowRgba = Rgba.FromCss(LowColor);
    var highRgba = Rgba.FromCss(HighColor);
    Rgba? midRgba = MidColor != null ? Rgba.FromCss(MidColor) : null;

    if (CellWidth <= 0 || CellHeight <= 0) return;
    var (bounds, cols) = MeasureData();
    if (!bounds.HasData) return;
    bounds = bounds.Resolve(MinValue, MaxValue);

    int rowLabelWidth = MeasureLabels();
    int colLabelHeight = ColumnLabels != null ? 1 : 0;
    int gridX = x + rowLabelWidth;
    int gridY = y + colLabelHeight;

    int rows = Data.Count;
    int visibleColumns = w <= rowLabelWidth ? 0 : 1 + (w - rowLabelWidth - 1) / CellWidth;
    cols = Math.Min(cols, visibleColumns);
    rows = Math.Min(rows, h <= colLabelHeight ? 0 : 1 + (h - colLabelHeight - 1) / CellHeight);

    PaintColumnLabels(buffer, gridX, cols, labelFg, bg);

    // Render cells
    for (int r = 0; r < rows; r++)
    {
      int ry = gridY + r * CellHeight;

      // Row label
      if (RowLabels != null && r < RowLabels.Count)
      {
        var labelText = RowLabels[r];
        int labelTextWidth = CellBuffer.GetTextWidth(labelText.AsSpan());
        buffer.DrawText(x + rowLabelWidth - 1 - labelTextWidth, ry, labelText, labelFg, bg);
      }

      for (int c = 0; c < cols && c < Data[r].Count; c++)
      {
        int cx = gridX + c * CellWidth;

        if (!double.IsFinite(Data[r][c])) continue;
        double ratio = bounds.Fraction(Data[r][c]) * progress;

        var cellColor = InterpolateColor(lowRgba, midRgba, highRgba, ratio);

        PaintCell(buffer, cx, ry, Data[r][c], cellColor, bg);
      }
    }
  }

  private (ChartRange Range, int Columns) MeasureData()
  {
    var bounds = ChartRange.Empty;
    int cols = 0;
    for (int r = 0; r < Data.Count; r++)
    {
      cols = Math.Max(cols, Data[r].Count);
      for (int c = 0; c < Data[r].Count; c++)
        bounds = bounds.Include(Data[r][c]);
    }
    return (bounds, cols);
  }

  private int MeasureLabels()
  {
    // Layout: row labels on left
    int rowLabelWidth = 0;
    if (RowLabels != null)
    {
      for (int i = 0; i < RowLabels.Count; i++)
        rowLabelWidth = Math.Max(rowLabelWidth, CellBuffer.GetTextWidth(RowLabels[i].AsSpan()));
      rowLabelWidth += 1;
    }

    return rowLabelWidth;
  }

  private void PaintColumnLabels(RenderBuffer buffer, int gridX, int cols, Rgba labelFg, Rgba bg)
  {
    // Column labels
    if (ColumnLabels != null)
    {
      for (int c = 0; c < cols && c < ColumnLabels.Count; c++)
      {
        int cx = gridX + c * CellWidth;
        var label = CellBuffer.TruncateToCellWidth(ColumnLabels[c], CellWidth);
        if (cx + CellBuffer.GetTextWidth(label.AsSpan()) <= ScreenX + ComputedWidth)
          buffer.DrawText(cx, ScreenY, label, labelFg, bg);
      }
    }
  }

  private void PaintCell(RenderBuffer buffer, int x, int y, double value, Rgba color, Rgba background)
  {
    int width = Math.Min(CellWidth, ScreenX + ComputedWidth - x);
    int height = Math.Min(CellHeight, ScreenY + ComputedHeight - y);
    for (int dy = 0; dy < height; dy++)
      for (int dx = 0; dx < width; dx++)
        buffer.SetCell(x + dx, y + dy, '█', color, background);

    if (ShowValues && CellWidth >= 3)
      buffer.DrawText(x, y, CellBuffer.TruncateToCellWidth(value.ToString("F1"), width), GetContrastColor(color), color);
  }

  private static Rgba InterpolateColor(Rgba low, Rgba? mid, Rgba high, double ratio)
  {
    if (mid.HasValue)
    {
      if (ratio < 0.5)
      {
        double t = ratio * 2;
        return LerpColor(low, mid.Value, t);
      }
      else
      {
        double t = (ratio - 0.5) * 2;
        return LerpColor(mid.Value, high, t);
      }
    }
    return LerpColor(low, high, ratio);
  }

  private static Rgba LerpColor(Rgba a, Rgba b, double t)
  {
    int r = (int)(a.RedByte + (b.RedByte - a.RedByte) * t);
    int g = (int)(a.GreenByte + (b.GreenByte - a.GreenByte) * t);
    int bl = (int)(a.BlueByte + (b.BlueByte - a.BlueByte) * t);
    return Rgba.FromInts(Math.Clamp(r, 0, 255), Math.Clamp(g, 0, 255), Math.Clamp(bl, 0, 255));
  }

  private static Rgba GetContrastColor(Rgba color)
  {
    // Luminance-based contrast
    double lum = 0.299 * color.RedByte + 0.587 * color.GreenByte + 0.114 * color.BlueByte;
    return lum > 128 ? Rgba.FromInts(0, 0, 0) : Rgba.FromInts(255, 255, 255);
  }
}
