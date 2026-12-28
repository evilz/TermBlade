using Microsoft.Extensions.Options;
using TermBlade.Core.Ansi;
using TermBlade.Core.Buffer;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;
using TermBlade.Razor.Hosting;

namespace TermBlade.Tests;

public class FrameTests
{
  [Theory]
  [InlineData(0, 1)]
  [InlineData(1, -1)]
  [InlineData(-1, -1)]
  [InlineData(65536, 65536)]
  [InlineData(int.MaxValue, 1)]
  public void InvalidDimensionsLeaveTheLastFrameIntact(int width, int height)
  {
    Assert.Throws<ArgumentOutOfRangeException>(() => new CellBuffer(width, height));
    Assert.Throws<ArgumentOutOfRangeException>(() => new RenderBuffer(width, height));
    Assert.Throws<ArgumentOutOfRangeException>(() => new FrameBufferRenderable(null, width, height));
    using var renderer = new Renderer(2, 1, TextWriter.Null);
    var cells = renderer.GetFrameBuffer();
    cells.SetCell(1, 0, 'X', default, default);
    Assert.Throws<ArgumentOutOfRangeException>(() => renderer.Resize(width, height));
    Assert.Equal((2, 1), (renderer.Width, renderer.Height));
    Assert.Equal((2, 1), (cells.Width, cells.Height));
    Assert.Equal('X', cells.GetCell(1, 0)!.Value.Codepoint);
    renderer.Render();
  }

  [Fact]
  public void InvalidScalarOrPartialClipIsRejectedBeforeDrawing()
  {
    using var cells = new CellBuffer(2, 1);
    var frame = new RenderBuffer(2, 1);
    Assert.Throws<ArgumentOutOfRangeException>(() => cells.SetCell(0, 0, 0xD800, default, default));
    Assert.Throws<ArgumentOutOfRangeException>(() => frame.SetCell(0, 0, 0x110000, default, default));
    frame.SetClipRegion(1, 0, int.MaxValue, 1);
    Assert.Throws<ArgumentException>(() => frame.SetClipRegion(1, null, 2, null));
    Assert.Throws<ArgumentOutOfRangeException>(() => frame.SetClipRegion(0, 0, -1, 1));
    frame.FillRect(-1, 0, int.MaxValue, 1, default);
    frame.SetCell(0, 0, 'Z', default, default);
    frame.SetCell(1, 0, 0x1F600, default, default);
    Assert.Equal(' ', frame.GetCell(0, 0)!.Value.Codepoint);
    Assert.Equal(0x1F600, frame.GetCell(1, 0)!.Value.Codepoint);
  }

  [Theory]
  [InlineData("tiny", "A")]
  [InlineData("shade", " ░░░ ")]
  [InlineData("slick", " ╱╱╱ ")]
  [InlineData("BLOCK", " ▄▄▄ ")]
  [InlineData("unknown", " ▄▄▄ ")]
  public void FontLookupPreservesCaseAndFallback(string name, string expected)
  {
    var font = new ASCIIFontRenderable(null) { Text = "a界", Font = name };
    font.LayoutNode.ComputedWidth = 12;
    font.LayoutNode.ComputedHeight = 3;
    var buffer = new RenderBuffer(12, 3);
    font.Render(buffer, 0);
    var row = new string(Enumerable.Range(0, 12).Select(i => (char)buffer.GetCell(i, 0)!.Value.Codepoint).ToArray());
    Assert.Equal(expected.PadRight(12), row);
    Assert.Equal(1, font.ColumnToTextIndex(expected.Length + 1));
  }

  [Fact]
  public void HexChannelsAreParsedInPairsOrDuplicatedForShortNotation()
  {
    Assert.Equal(Rgba.FromInts(170, 187, 204, 221), Rgba.FromCss("#AbCd"));
    Assert.Equal(Rgba.FromInts(10, 11, 12, 13), Rgba.FromCss("0a0b0c0d"));
    Assert.Equal(Rgba.FromCss("#ff00ff"), Rgba.FromHex("aa"));
    Assert.Throws<FormatException>(() => Rgba.FromHex("xxff00"));
  }

  [Fact]
  public void BorderClipsLongEdgesWithoutWrappingTheFarCorner()
  {
    var frame = new RenderBuffer(6, 3);
    frame.SetClipRegion(1, 0, 4, 3);
    frame.DrawBorder(2, 0, int.MaxValue, int.MaxValue, "single", default, default);
    Assert.Equal('┌', frame.GetCell(2, 0)!.Value.Codepoint);
    Assert.Equal('─', frame.GetCell(4, 0)!.Value.Codepoint);
    Assert.Equal('│', frame.GetCell(2, 2)!.Value.Codepoint);
    Assert.Equal(' ', frame.GetCell(5, 0)!.Value.Codepoint);
  }

  [Theory]
  [InlineData("DoUbLe", "╔═╗╚═╝")]
  [InlineData("rounded", "╭─╮╰─╯")]
  [InlineData("spf", "╭─╮╰─╯")]
  [InlineData("heavy", "┏━┓┗━┛")]
  [InlineData("thick", "┏━┓┗━┛")]
  [InlineData("dashed", "┌╌┐└╌┘")]
  [InlineData("ascii", "+-++-+")]
  [InlineData("unknown", "┌─┐└─┘")]
  public void BordersKeepTheirStyle(string style, string expected)
  {
    var frame = new RenderBuffer(3, 2);
    frame.DrawBorder(0, 0, 3, 2, style, default, default);
    for (int i = 0; i < expected.Length; i++)
      Assert.Equal(expected[i], frame.GetCell(i % 3, i / 3)!.Value.Codepoint);
  }

  [Theory]
  [InlineData(true, "right")]
  [InlineData(false, "center")]
  [InlineData(false, "left")]
  public void TextLeavesAdjacentCellsIntact(bool wrap, string align)
  {
    var frame = new RenderBuffer(5, 2);
    frame.SetCell(3, 0, '!', default, default);
    var text = new TextRenderable(null) { Content = "AB界DE", Wrap = wrap, TextAlign = align };
    text.LayoutNode.ComputedWidth = 3;
    text.LayoutNode.ComputedHeight = 2;
    text.Render(frame, 0);
    Assert.Equal('!', frame.GetCell(3, 0)!.Value.Codepoint);
    Assert.Equal(wrap ? '界' : ' ', frame.GetCell(0, 1)!.Value.Codepoint);
    Assert.Equal(' ', frame.GetCell(3, 1)!.Value.Codepoint);
    text.LayoutNode.ComputedWidth = 0;
    text.Content = "changed";
    text.Render(frame, 0);
    Assert.Equal('!', frame.GetCell(3, 0)!.Value.Codepoint);
  }

  [Fact]
  public void NestedScrollClipsAndCoordinatesSurviveThrowingChildren()
  {
    var frame = new RenderBuffer(8, 2);
    frame.SetClipRegion(1, 0, 5, 1);
    var outer = Scroll(4);
    var inner = Scroll(7);
    outer.ScrollX = 1;
    inner.Add(new Probe(buffer => buffer.DrawText(0, 0, "ABCDEFGH", default, default)));
    outer.Add(inner);
    outer.Render(frame, 0);
    Assert.Equal(' ', frame.GetCell(0, 0)!.Value.Codepoint);
    Assert.Equal('D', frame.GetCell(3, 0)!.Value.Codepoint);
    Assert.Equal(' ', frame.GetCell(4, 0)!.Value.Codepoint);

    inner.Add(new Probe(_ => throw new InvalidOperationException()));
    Assert.Throws<InvalidOperationException>(() => outer.Render(frame, 0));
    Assert.Equal(0, outer.ScreenX);
    Assert.Equal(-1, inner.ScreenX);
    frame.DrawText(5, 0, "XY", default, default);
    Assert.Equal('X', frame.GetCell(5, 0)!.Value.Codepoint);
    Assert.Equal(' ', frame.GetCell(6, 0)!.Value.Codepoint);
  }

  [Fact]
  public void OpacityMultipliesAcrossChildrenAndRestoresTheParent()
  {
    var frame = new RenderBuffer(2, 1);
    var blue = Rgba.FromIndex(4);
    frame.Clear(blue);
    var root = new TextRenderable(null) { Opacity = 0 };
    var child = new Probe(b => b.DrawText(0, 0, "X", Rgba.FromInts(255, 255, 255), default));
    root.Add(child);
    root.Render(frame, 0);
    Assert.Equal(' ', frame.GetCell(0, 0)!.Value.Codepoint);
    root.Opacity = 0.5f;
    child.Opacity = 0.5f;
    root.Render(frame, 0);
    var pixel = frame.GetCell(0, 0)!.Value;
    Assert.Equal(blue, pixel.Bg);
    Assert.Equal(64, pixel.Fg.RedByte);
    frame.SetCell(1, 0, 'Y', blue, blue);
    Assert.Equal(blue, frame.GetCell(1, 0)!.Value.Fg);
    Assert.Throws<ArgumentOutOfRangeException>(() => root.Opacity = float.NaN);
    Assert.Throws<ArgumentOutOfRangeException>(() => root.Opacity = 1.1f);
  }

  private static ScrollBoxRenderable Scroll(int width)
  {
    var box = new ScrollBoxRenderable(null) { Border = false, ShowVerticalScrollbar = false };
    box.LayoutNode.ComputedWidth = width;
    box.LayoutNode.ComputedHeight = 1;
    return box;
  }

  [Fact]
  public void ConcurrentChildUpdatesCannotCorruptRenderOrLayoutSnapshots()
  {
    var parent = Scroll(8);
    var frame = new RenderBuffer(8, 1);
    Parallel.Invoke(() =>
    {
      for (int i = 0; i < 1000; i++)
      {
        var child = new Probe(_ => { });
        parent.Add(child);
        child.ZIndex = i;
        parent.Remove(child.Id);
      }
    }, () =>
    {
      for (int i = 0; i < 1000; i++)
      {
        Core.Layout.FlexLayout.Calculate(parent.LayoutNode, 8, 1);
        parent.Render(frame, 0);
      }
    });
    Assert.Empty(parent.GetChildren());
    Assert.Empty(parent.LayoutNode.Children);
  }

  [Fact]
  public void ChildOrderIsStableAndRespondsToChanges()
  {
    var frame = new RenderBuffer(8, 1);
    var parent = Scroll(8);
    var order = new List<int>();
    var a = new Probe(_ => order.Add(1));
    var b = new Probe(_ => order.Add(2));
    parent.Add(a);
    parent.Add(b);
    parent.Render(frame, 0);
    b.ZIndex = -1;
    parent.Render(frame, 0);
    b.Visible = false;
    parent.Render(frame, 0);
    b.Visible = true;
    parent.Remove(a.Id);
    parent.Render(frame, 0);
    Assert.Equal([1, 2, 2, 1, 1, 2], order);
  }

  [Fact]
  public void BothRenderersAgreeOnStyledGraphemeChanges()
  {
    using var cli = new CliRenderer(new() { Testing = true, TestingWidth = 3, TestingHeight = 1 });
    using var output = new StringWriter();
    using var standalone = new StringWriter();
    using var renderer = new Renderer(3, 1, standalone);
    var attrs = TextAttributes.Bold;
    var fg = Rgba.FromIndex(3);
    var bg = Rgba.DefaultBackground();
    cli.Root.Add(new Probe(frame => frame.DrawText(0, 0, "e\u0301XY", fg, bg, attrs)));
    renderer.Render();
    foreach (var style in new[] { TextAttributes.Bold, TextAttributes.None, TextAttributes.None })
    {
      attrs = style;
      standalone.GetStringBuilder().Clear();
      output.GetStringBuilder().Clear();
      renderer.GetFrameBuffer().DrawText("e\u0301XY", 0, 0, fg, bg, attrs);
      renderer.Render();
      cli.RenderFrame(output);
      Assert.Equal(standalone.ToString(), output.ToString());
    }
  }

  [Fact]
  public void CliBuffersAlternateWithoutLeakingTextOrClip()
  {
    var config = new CliRendererConfig { Testing = true, TestingWidth = 2, TestingHeight = 1, TargetFps = 1 };
    using var renderer = new CliRenderer(config);
    config.Testing = false;
    config.TargetFps = 0;
    using var output = new StringWriter();
    var mark = "A";
    renderer.Root.Add(new Probe(buffer =>
    {
      buffer.DrawText(0, 0, mark, Rgba.FromInts(255, 255, 255), Rgba.FromInts(0, 0, 0));
      buffer.SetClipRegion(0, 0, 0, 0);
    }));
    renderer.RenderFrame(output);
    Assert.Equal("\x1b[1;1H\x1b[0m\x1b[38;2;255;255;255m\x1b[48;2;0;0;0mA\x1b[1;2H ", output.ToString());
    output.GetStringBuilder().Clear();
    renderer.RenderFrame(output);
    Assert.Equal("", output.ToString());
    mark = "XY";
    renderer.RenderFrame(output);
    Assert.EndsWith("X\x1b[1;2HY", output.ToString());
    mark = "";
    renderer.RenderFrame(output);
    Assert.EndsWith(" \x1b[1;2H ", output.ToString());
  }

  [Fact]
  public void CliErrorsIdentifyTheFailingComponentAndDiscardPartialOutput()
  {
    using var renderer = new CliRenderer(new() { Testing = true });
    using var output = new StringWriter();
    var error = new InvalidOperationException("test");
    var child = new Probe(_ => throw error);
    renderer.Root.Add(child);
    Assert.Same(error, Assert.Throws<InvalidOperationException>(() => renderer.RenderFrame(output)));
    Assert.Equal(child.Id, error.Data["TermBlade.Renderable"]);
    Assert.Empty(output.ToString());
  }

  [Theory]
  [InlineData(0, 1, "blue")]
  [InlineData(-1, 1, null)]
  [InlineData(30, 0, "red")]
  [InlineData(30, 1, "#zzzzzz")]
  [InlineData(30, 1, "unknown")]
  public void InvalidOptionsFailDuringRazorHostConstruction(int fps, int width, string? color)
  {
    var options = Options.Create(new TermBladeRazorOptions { TargetFps = fps, TestingWidth = width, BackgroundColor = color });
    Assert.ThrowsAny<ArgumentException>(() => new TermBladeAppContext(options));
  }

  private sealed class Probe(Action<RenderBuffer> draw) : Renderable
  {
    protected override void RenderSelf(RenderBuffer buffer, double deltaTime) => draw(buffer);
  }
}
