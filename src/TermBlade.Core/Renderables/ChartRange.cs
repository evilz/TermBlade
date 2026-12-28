namespace TermBlade.Core.Renderables;

/// <summary>Finite bounds shared by line, heat and candlestick charts.</summary>
internal readonly record struct ChartRange(double Low, double High)
{
  internal static ChartRange Empty => new(double.PositiveInfinity, double.NegativeInfinity);
  internal bool HasData => Low <= High;

  internal ChartRange Include(double value) => double.IsFinite(value)
      ? new(Math.Min(Low, value), Math.Max(High, value)) : this;

  internal ChartRange Resolve(double? minimum, double? maximum)
  {
    if (!HasData) return Empty;
    double low = minimum is double a && double.IsFinite(a) ? a : Low;
    double high = maximum is double b && double.IsFinite(b) ? b : High;
    if (high < low) (low, high) = (high, low);
    if (high - low < 0.0001) high = low + 1;
    return new(low, high);
  }

  internal double Fraction(double value)
  {
    if (value <= Low || !double.IsFinite(value)) return 0;
    if (value >= High) return 1;
    return double.IsFinite(High - Low)
        ? (value - Low) / (High - Low)
        : (value / 2 - Low / 2) / (High / 2 - Low / 2);
  }

  internal int Row(double value, int height) => (int)((1 - Fraction(value)) * (height - 1));
  internal double Label(double distance) => High * (1 - distance) + Low * distance;
}
