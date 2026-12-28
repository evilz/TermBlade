namespace TermBlade.Core.Renderables;

// The two chart types differ in horizontal projection and axis labeling.
internal readonly struct LineSeries
{
  private readonly IReadOnlyList<double>? _values;
  private readonly IReadOnlyList<TimeSeriesPoint>? _samples;
  private readonly string? _format;

  internal LineSeries(IReadOnlyList<double> values) => _values = values;
  internal LineSeries(IReadOnlyList<TimeSeriesPoint> samples, string format) => (_samples, _format) = (samples, format);
  internal int Count => _samples?.Count ?? _values!.Count;
  internal double this[int index] => _samples == null ? _values![index] : _samples[index].Value;

  internal double X(int index, int dots)
  {
    if (Count < 2) return 0;
    if (_samples == null) return (double)index / (Count - 1) * (dots - 1);
    var first = _samples[0].Time;
    double seconds = (_samples[^1].Time - first).TotalSeconds;
    if (seconds <= 0) seconds = 1;
    double position = Math.Clamp((_samples[index].Time - first).TotalSeconds / seconds, 0, 1);
    return Math.Truncate(position * (dots - 1));
  }

  internal int LabelCount(int width) => _samples == null
      ? Math.Max(2, Math.Min(Count, width / 6))
      : Math.Clamp(width / 8, 2, Math.Min(Count, 8));

  internal string Label(int index) => _samples == null ? Format(index) : _samples[index].Time.ToString(_format);
  internal static string Format(double value) => value.ToString(Math.Abs(value) >= 1000 ? "F0" : "F2");
}
