using System.Globalization;
using TermBlade.Core.Ansi;
using TermBlade.Core.Buffer;
using TermBlade.Core.Rendering;

namespace TermBlade.Core.Renderables;

internal static class EditableLine
{
  internal static void Draw(RenderBuffer buffer, int x, int y, int width, ReadOnlySpan<char> line,
      int cursor, Rgba fg, Rgba bg, Rgba cursorColor)
  {
    int offset = 0;
    int column = 0;
    int length = 0;
    int cells = 1;
    if (cursor >= 0)
    {
      column = CellBuffer.GetTextWidth(line[..cursor]);
      if (cursor < line.Length)
      {
        length = StringInfo.GetNextTextElementLength(line[cursor..]);
        cells = CellBuffer.GraphemeWidth(line.Slice(cursor, length));
      }
      while (offset < cursor && column + cells > width)
      {
        int count = StringInfo.GetNextTextElementLength(line[offset..]);
        column -= CellBuffer.GraphemeWidth(line.Slice(offset, count));
        offset += count;
      }
    }

    var clip = buffer.Clip;
    try
    {
      buffer.IntersectClip(x, y, width, 1);
      buffer.DrawTextSpan(x, y, line[offset..], fg, bg);
      if (cursor >= 0)
        buffer.DrawGrapheme(x + column, y, length == 0 ? " " : line.Slice(cursor, length), cells, bg, cursorColor, 0);
    }
    finally
    {
      buffer.Clip = clip;
    }
  }
}
