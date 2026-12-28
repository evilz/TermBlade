using TermBlade.Core.Ansi;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Tests;

public class ChartGeometryTests
{
  [Fact]
  public void RangeExcludesNonfiniteSamplesAndClampsPartialBounds()
  {
    var bounds = ChartRange.Empty.Include(double.NaN).Include(double.PositiveInfinity);
    Assert.False(bounds.HasData);
    bounds = bounds.Include(-4).Include(8).Resolve(-2, 2);
    Assert.Equal(0, bounds.Row(8, 7));
    Assert.Equal(3, bounds.Row(0, 7));
    Assert.Equal(6, bounds.Row(-4, 7));
    Assert.Equal(0.5, new ChartRange(double.MinValue, double.MaxValue).Fraction(0));
    Assert.Equal(3, ChartRange.Empty.Include(2).Resolve(null, null).High);
  }

  [Fact]
  public void IndexAndTimeProjectionsUseDifferentHorizontalSpacing()
  {
    var start = DateTimeOffset.UnixEpoch;
    var indexed = new LineSeries(new double[] { 1, 2, 3 });
    var timed = new LineSeries([new(start, 1), new(start.AddMinutes(1), 2), new(start.AddMinutes(10), 3)], "HHmm");
    Assert.Equal(5, indexed.X(1, 11));
    Assert.Equal(1, timed.X(1, 11));
    Assert.Equal("0001", timed.Label(1));
  }

  [Fact]
  public void SinglePointAndGapsDoNotRetainOldPixels()
  {
    var chart = new LineChartRenderable(null) { Data = [1, 1], ShowXAxis = false, ShowYAxis = false };
    Assert.Equal("⣀⣀⣀", Row(Draw(chart, 3, 1)));
    chart.Data = [2];
    Assert.Equal("⡀  ", Row(Draw(chart, 3, 1)));
    chart.Data = [0, double.NaN, 0];
    Assert.Equal("⡀ ⢀", Row(Draw(chart, 3, 1)));
    chart.Data = [];
    Assert.Equal("   ", Row(Draw(chart, 3, 1)));
  }

  [Fact]
  public void BothChartsRenderTheSameConstantSeriesAndClipLongTitles()
  {
    var start = DateTimeOffset.UnixEpoch;
    var chart = new TimeSeriesLineChartRenderable(null)
    {
      Data = [new(start, -1), new(start.AddMinutes(3), -1)],
      ShowXAxis = false,
      ShowYAxis = false
    };
    Assert.Equal("⣀⣀⣀", Row(Draw(chart, 3, 1)));
    chart.Title = "abcdef";
    Assert.Equal("abc", Row(Draw(chart, 3, 1)));
    chart.Title = null;
    chart.ShowXAxis = true;
    chart.TimeFormat = "HHmm";
    Assert.Contains("0003", Row(Draw(chart, 16, 3), 2));
  }

  [Fact]
  public void CandlesSkipNonfiniteValuesAndKeepDojiFlat()
  {
    var chart = new CandlestickChartRenderable(null)
    {
      Data = [new(5, 5, 5, 5), new(double.NaN, 6, 4, 5)],
      ShowXAxis = false,
      ShowYAxis = false,
      CandleWidth = 3,
      CandleGap = 1
    };
    Assert.Equal("───     ", Row(Draw(chart, 8, 3), 1));
    Assert.Equal("  ", Row(Draw(chart, 2, 1)));
  }

  [Fact]
  public void HeatMapSkipsHolesAndPieCanDrawAFullCircle()
  {
    var map = new HeatMapRenderable(null) { Data = [[-1, double.NaN, 1]], CellWidth = 1 };
    var heat = Draw(map, 3, 1);
    Assert.Equal("█ █", Row(heat));
    Assert.NotEqual(heat.GetCell(0, 0)!.Value.Fg, heat.GetCell(2, 0)!.Value.Fg);
    var pie = new PieChartRenderable(null) { Data = [new(-1), new(double.NaN), new(1)], ShowLabels = false };
    Assert.Equal('█', Draw(pie, 9, 5).GetCell(4, 2)!.Value.Codepoint);
    pie.Data = [new(double.MaxValue), new(double.MaxValue)];
    Assert.Equal('█', Draw(pie, 9, 5).GetCell(4, 2)!.Value.Codepoint);
    pie.Data = [new(0)];
    Assert.Equal("         ", Row(Draw(pie, 9, 5), 2));
  }

  private static RenderBuffer Draw(Renderable chart, int width, int height)
  {
    var buffer = new RenderBuffer(width + 1, height);
    chart.LayoutNode.ComputedWidth = width;
    chart.LayoutNode.ComputedHeight = height;
    buffer.SetCell(width, 0, '!', Rgba.DefaultForeground(), Rgba.DefaultBackground());
    chart.Render(buffer, 0);
    Assert.Equal('!', buffer.GetCell(width, 0)!.Value.Codepoint);
    Assert.Equal((0, 0, width + 1, height), buffer.Clip);
    return buffer;
  }

  private static string Row(RenderBuffer buffer, int y = 0) =>
      new(Enumerable.Range(0, buffer.Width - 1).Select(x => (char)buffer.GetCell(x, y)!.Value.Codepoint).ToArray());
}
