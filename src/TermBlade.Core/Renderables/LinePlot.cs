using TermBlade.Core.Ansi;
using TermBlade.Core.Buffer;
using TermBlade.Core.Rendering;

namespace TermBlade.Core.Renderables;

internal sealed class LinePlot
{
  private static ReadOnlySpan<byte> DotBits => [1, 2, 4, 64, 8, 16, 32, 128];
  private byte[] _dots = [];
  private int[] _fillStart = [];
  private ChartAnimation _animation;

  internal readonly record struct Style(string Line, string? Fill, string Labels, string? Background,
      string? Title, bool ShowX, bool ShowY, double? Minimum, double? Maximum, double Duration);

  internal void Draw(Renderable owner, RenderBuffer buffer, LineSeries data, Style style, double deltaTime)
  {
    if (owner.ComputedWidth <= 0 || owner.ComputedHeight <= 0 || data.Count == 0) return;
    var bounds = ChartRange.Empty;
    for (int i = 0; i < data.Count; i++) bounds = bounds.Include(data[i]);
    if (!bounds.HasData) return;
    bounds = bounds.Resolve(style.Minimum, style.Maximum);

    var foreground = Rgba.FromCss(style.Line);
    var background = style.Background == null ? Rgba.FromInts(0, 0, 0, 0) : Rgba.FromCss(style.Background);
    var clip = buffer.Clip;
    try
    {
      int x = owner.ScreenX, y = owner.ScreenY;
      buffer.IntersectClip(x, y, owner.ComputedWidth, owner.ComputedHeight);
      if (style.Title != null) buffer.DrawText(x, y++, style.Title, foreground, background, TextAttributes.Bold);
      int inset = style.ShowY ? 7 : 0;
      int width = owner.ComputedWidth - inset;
      int height = owner.ComputedHeight - (y - owner.ScreenY) - (style.ShowX ? 1 : 0);
      if (width <= 0 || height <= 0) return;

      var plot = new Area(x + inset, y, width, height, background);
      var progress = _animation.Advance(owner, style.Duration, deltaTime);
      Rasterize(data, plot, bounds, Math.Max(1, (int)(data.Count * progress)));
      Paint(buffer, plot, foreground, style.Fill == null ? null : Rgba.FromCss(style.Fill));
      DrawAxes(buffer, plot, data, bounds, style);
    }
    finally
    {
      buffer.Clip = clip;
    }
  }

  private readonly record struct Area(int X, int Y, int Width, int Height, Rgba Background);

  private void Rasterize(LineSeries data, Area area, ChartRange bounds, int count)
  {
    int length = checked(area.Width * area.Height);
    if (_dots.Length < length) _dots = new byte[length];
    else Array.Clear(_dots, 0, length);
    if (_fillStart.Length < area.Width) _fillStart = new int[area.Width];
    _fillStart.AsSpan(0, area.Width).Fill(area.Height);

    double previousX = 0;
    int previousY = -1;
    for (int i = 0; i < count; i++)
    {
      double value = data[i];
      if (!double.IsFinite(value))
      {
        previousY = -1;
        continue;
      }
      double x = data.X(i, area.Width * 2);
      int y = bounds.Row(value, area.Height * 4);
      if (previousY < 0) Dot((int)x, y, area.Width);
      else Segment(previousX, previousY, x, y, area.Width);
      previousX = x;
      previousY = y;
    }
  }

  private void Segment(double fromX, int fromY, double toX, int toY, int width)
  {
    int steps = Math.Max(1, Math.Max(Math.Abs((int)toX - (int)fromX), Math.Abs(toY - fromY)));
    for (int i = 0; i <= steps; i++)
    {
      double fraction = (double)i / steps;
      Dot((int)(fromX + (toX - fromX) * fraction), (int)(fromY + (toY - fromY) * fraction), width);
    }
  }

  private void Dot(int x, int y, int width)
  {
    _dots[y / 4 * width + x / 2] |= DotBits[x % 2 * 4 + y % 4];
    _fillStart[x / 2] = Math.Min(_fillStart[x / 2], y / 4);
  }

  private void Paint(RenderBuffer buffer, Area area, Rgba line, Rgba? fill)
  {
    for (int row = 0; row < area.Height; row++)
    {
      for (int col = 0; col < area.Width; col++)
      {
        int mask = _dots[row * area.Width + col];
        if (mask != 0)
          buffer.SetCell(area.X + col, area.Y + row, 0x2800 + mask, line, area.Background);
        else if (fill is Rgba color && row > _fillStart[col])
        {
          double distance = (double)(row - _fillStart[col]) / area.Height;
          int alpha = Math.Clamp((int)(255 * (1 - distance * 1.5)), 20, 200);
          var shade = Rgba.FromInts(color.RedByte, color.GreenByte, color.BlueByte, alpha);
          buffer.SetCell(area.X + col, area.Y + row, '░', shade, area.Background);
        }
      }
    }
  }

  private static void DrawAxes(RenderBuffer buffer, Area area, LineSeries data, ChartRange bounds, Style style)
  {
    var color = Rgba.FromCss(style.Labels);
    if (style.ShowY)
    {
      int count = Math.Min(area.Height, 6);
      for (int i = 0; i < count; i++)
      {
        double ratio = (double)i / Math.Max(1, count - 1);
        string label = LineSeries.Format(bounds.Label(ratio)).PadLeft(6);
        buffer.DrawText(area.X - 7, area.Y + (int)(ratio * (area.Height - 1)),
            CellBuffer.TruncateToCellWidth(label, 6), color, area.Background);
      }
    }
    if (!style.ShowX || data.Count < 2) return;
    int labels = data.LabelCount(area.Width);
    for (int i = 0; i < labels; i++)
    {
      double ratio = (double)i / (labels - 1);
      string label = CellBuffer.TruncateToCellWidth(data.Label((int)(ratio * (data.Count - 1))), area.Width);
      int x = Math.Min((int)(ratio * (area.Width - 1)), area.Width - CellBuffer.GetTextWidth(label.AsSpan()));
      buffer.DrawText(area.X + x, area.Y + area.Height, label, color, area.Background);
    }
  }
}
