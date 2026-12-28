#:project ../src/TermBlade.Core/TermBlade.Core.csproj
using System.Collections.Frozen;
using System.Diagnostics;
using System.Reflection;
using TermBlade.Core.Renderables;

const string text = "TERMBLADE 0123456789? ABCDEFGHIJKLMNOPQRSTUVWXYZ";
foreach (var field in typeof(ASCIIFontRenderable).GetFields(BindingFlags.Static | BindingFlags.NonPublic))
{
  if (field.GetValue(null) is not FrozenDictionary<char, string[]> frozen) continue;
  var font = new Dictionary<char, string[]>(frozen);
  for (int pass = 0; pass < 4; pass++)
  {
    long hits = 0;
    var start = Stopwatch.GetTimestamp();
    for (int i = 0; i < 100000; i++)
      foreach (var ch in text)
        if (font.TryGetValue(ch, out var glyph)) hits += glyph.Length;
    var normalTime = Stopwatch.GetElapsedTime(start);
    start = Stopwatch.GetTimestamp();
    for (int i = 0; i < 100000; i++)
      foreach (var ch in text)
        if (frozen.TryGetValue(ch, out var glyph)) hits -= glyph.Length;
    var frozenTime = Stopwatch.GetElapsedTime(start);
    if (hits != 0) throw new InvalidOperationException("Glyph counts differ");
    if (pass > 0) Console.WriteLine($"{field.Name} dictionary {normalTime.TotalMilliseconds:F2} ms, frozen {frozenTime.TotalMilliseconds:F2} ms");
  }
}
