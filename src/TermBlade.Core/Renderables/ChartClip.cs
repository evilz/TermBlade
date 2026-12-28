using TermBlade.Core.Rendering;

namespace TermBlade.Core.Renderables;

internal readonly struct ChartClip : IDisposable
{
  private readonly RenderBuffer _buffer;
  private readonly (int Left, int Top, int Right, int Bottom) _previous;

  internal ChartClip(RenderBuffer buffer, Renderable chart)
  {
    _buffer = buffer;
    _previous = buffer.Clip;
    buffer.IntersectClip(chart.ScreenX, chart.ScreenY, chart.ComputedWidth, chart.ComputedHeight);
  }

  public void Dispose() => _buffer.Clip = _previous;
}
