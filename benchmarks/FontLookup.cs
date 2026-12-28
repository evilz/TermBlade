using System.Collections.Frozen;
using System.Diagnostics;

const string text = "TERMBLADE 0123456789? ABCDEFGHIJKLMNOPQRSTUVWXYZ";
// Match the two key sets in ASCIIFontRenderable. Glyph content does not affect a lookup.
const string tiny = "ABCDEFGHIJKLMNOPQRSTUVWXYZ 0123456789";
foreach (var keys in new[] { tiny, tiny + "!?.,:-/" })
{
  var font = keys.ToDictionary(c => c, c => new[] { c.ToString(), " ", " " });
  var frozen = font.ToFrozenDictionary();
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
    if (pass > 0) Console.WriteLine($"{keys.Length} keys dictionary {normalTime.TotalMilliseconds:F2} ms, frozen {frozenTime.TotalMilliseconds:F2} ms");
  }
}
