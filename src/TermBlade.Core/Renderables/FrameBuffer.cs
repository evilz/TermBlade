using TermBlade.Core.Ansi;
using TermBlade.Core.Rendering;

namespace TermBlade.Core.Renderables;

/// <summary>
/// Packs vertically adjacent pixels into terminal half blocks.
/// </summary>
public class FrameBufferRenderable : Renderable
{
  /// <summary>
  /// Horizontal resolution of the drawing surface in pixels.
  /// </summary>
  public int BufferWidth { get; }
  /// <summary>
  /// Vertical resolution of the drawing surface in pixels.
  /// </summary>
  public int BufferHeight { get; }

  private Rgba[]? _pixels;

  /// <summary>
  /// Packs vertically adjacent pixels into terminal half blocks.
  /// </summary>
  /// <param name="renderer">Renderer responsible for scheduling frames.</param>
  /// <param name="pixelWidth">Horizontal resolution in pixels.</param>
  /// <param name="pixelHeight">Number of pixel rows.</param>
  /// <exception cref="ArgumentOutOfRangeException">The dimensions are nonpositive or exceed array limits.</exception>
  public FrameBufferRenderable(CliRenderer? renderer, int pixelWidth, int pixelHeight) : base(renderer)
  {
    BufferWidth = pixelWidth;
    BufferHeight = pixelHeight;
    _pixels = new Rgba[Buffer.CellBuffer.ValidateSize(pixelWidth, pixelHeight)];
    Clear(Rgba.FromInts(0, 0, 0));
  }

  /// <summary>
  /// Changes the color of a single pixel on the drawing surface.
  /// </summary>
  /// <param name="x">Horizontal coordinate in the target surface.</param>
  /// <param name="y">Vertical coordinate in the target surface.</param>
  /// <param name="color">Color to apply to the output.</param>
  public void SetPixel(int x, int y, Rgba color)
  {
    var pixels = _pixels ?? throw new ObjectDisposedException(nameof(FrameBufferRenderable));
    if (x < 0 || x >= BufferWidth || y < 0 || y >= BufferHeight) return;
    pixels[y * BufferWidth + x] = color;
  }

  /// <summary>
  /// Restores the drawing surface to a blank state.
  /// </summary>
  /// <param name="color">Color to apply to the output.</param>
  public void Clear(Rgba color)
  {
    var pixels = _pixels ?? throw new ObjectDisposedException(nameof(FrameBufferRenderable));
    for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
  }

  /// <summary>
  /// Rasterizes a line between two pixel coordinates.
  /// </summary>
  /// <param name="x1">Starting pixel column.</param>
  /// <param name="y1">Starting pixel row.</param>
  /// <param name="x2">Ending pixel column.</param>
  /// <param name="y2">Ending pixel row.</param>
  /// <param name="color">Color to apply to the output.</param>
  public void DrawLine(int x1, int y1, int x2, int y2, Rgba color)
  {
    int dx = Math.Abs(x2 - x1), dy = Math.Abs(y2 - y1);
    int sx = x1 < x2 ? 1 : -1;
    int sy = y1 < y2 ? 1 : -1;
    int err = dx - dy;

    while (true)
    {
      SetPixel(x1, y1, color);
      if (x1 == x2 && y1 == y2) break;
      int e2 = 2 * err;
      if (e2 > -dy) { err -= dy; x1 += sx; }
      if (e2 < dx) { err += dx; y1 += sy; }
    }
  }

  /// <summary>
  /// Fills the specified rectangle with the supplied color.
  /// </summary>
  /// <param name="px">Left pixel coordinate.</param>
  /// <param name="py">Top pixel coordinate.</param>
  /// <param name="pw">Rectangle width in pixels.</param>
  /// <param name="ph">Rectangle height in pixels.</param>
  /// <param name="color">Color to apply to the output.</param>
  public void FillRect(int px, int py, int pw, int ph, Rgba color)
  {
    for (int y = py; y < py + ph; y++)
      for (int x = px; x < px + pw; x++)
        SetPixel(x, y, color);
  }

  /// <summary>
  /// Draws a circle around the specified center in pixel coordinates.
  /// </summary>
  /// <param name="cx">Horizontal center in pixels.</param>
  /// <param name="cy">Vertical center in pixels.</param>
  /// <param name="r">Red channel component.</param>
  /// <param name="color">Color to apply to the output.</param>
  public void DrawCircle(int cx, int cy, int r, Rgba color)
  {
    for (float angle = 0; angle < 2 * MathF.PI; angle += 0.01f)
    {
      int px = (int)(cx + r * MathF.Cos(angle));
      int py = (int)(cy + r * MathF.Sin(angle));
      SetPixel(px, py, color);
    }
  }

  /// <inheritdoc />
  protected override void RenderSelf(RenderBuffer buffer, double deltaTime)
  {
    int sx = ScreenX, sy = ScreenY, w = ComputedWidth, h = ComputedHeight;
    var pixels = _pixels;
    if (pixels == null || w <= 0 || h <= 0 || BufferWidth <= 0 || BufferHeight <= 0) return;

    // Each cell is 2 pixel rows (top=fg with ▀, bottom=bg)
    for (int cy = 0; cy < h; cy++)
    {
      for (int cx = 0; cx < w; cx++)
      {
        int px = Math.Clamp(cx * BufferWidth / Math.Max(1, w), 0, BufferWidth - 1);
        int py1 = Math.Clamp((cy * 2) * BufferHeight / Math.Max(1, h * 2), 0, BufferHeight - 1);
        int py2 = Math.Clamp((cy * 2 + 1) * BufferHeight / Math.Max(1, h * 2), 0, BufferHeight - 1);

        var topColor = pixels[py1 * BufferWidth + px];
        var botColor = pixels[py2 * BufferWidth + px];

        buffer.SetCell(sx + cx, sy + cy, '▀', topColor, botColor);
      }
    }
  }

  /// <inheritdoc />
  protected override void DisposeResources()
  {
    _pixels = null;
    base.DisposeResources();
  }
}
