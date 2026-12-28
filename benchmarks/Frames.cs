#:project ../src/TermBlade.Core/TermBlade.Core.csproj
using System.Diagnostics;
using TermBlade.Core.Ansi;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

const int width = 80, height = 24;
var fg = Rgba.FromInts(255, 255, 255);
var bg = Rgba.FromInts(0, 0, 0);
using var renderer = new Renderer(width, height, TextWriter.Null);
var frame = renderer.GetFrameBuffer();
Measure("unchanged", _ => renderer.Render());
Measure("one cell", i =>
{
  frame.SetCell(0, 0, (i & 1) == 0 ? 'A' : 'B', fg, bg);
  renderer.Render();
});
Measure("full", i =>
{
  frame.Clear((i & 1) == 0 ? fg : bg);
  renderer.Render();
});

var root = new TextRenderable(null);
for (var i = 0; i < 50; i++)
  root.Add(new TextRenderable(null) { ZIndex = i % 3 });
var buffer = new RenderBuffer(width, height);
Measure("traversal + border", _ =>
{
  root.Render(buffer, 0);
  buffer.DrawBorder(0, 0, width, height, "rounded", fg, bg);
});

var scroll = new ScrollBoxRenderable(null) { Border = true };
scroll.Add(root);
TermBlade.Core.Layout.FlexLayout.Calculate(scroll.LayoutNode, width, height);
Measure("scroll + children + border", _ => scroll.Render(buffer, 0));

static void Measure(string name, Action<int> render)
{
  const int count = 2000;
  for (int i = 0; i < 500; i++) render(i);
  var start = Stopwatch.GetTimestamp();
  var bytes = GC.GetAllocatedBytesForCurrentThread();
  for (int i = 0; i < count; i++) render(i);
  bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
  var elapsed = Stopwatch.GetElapsedTime(start);
  Console.WriteLine($"{name}: {bytes / count} B/frame, {elapsed.TotalMicroseconds / count:F2} us/frame");
}
