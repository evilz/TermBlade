namespace TermBlade.Core.Renderables;

internal struct ChartAnimation
{
  private double _elapsed;

  internal double Advance(Renderable chart, double duration, double deltaTime)
  {
    if (duration <= 0 || !double.IsFinite(duration) || _elapsed >= duration) return 1;
    _elapsed = Math.Clamp(_elapsed + deltaTime, 0, duration);
    if (_elapsed < duration) chart.RequestRender();
    double remaining = 1 - _elapsed / duration;
    return 1 - remaining * remaining;
  }
}
