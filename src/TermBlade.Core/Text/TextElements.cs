using System.Globalization;

namespace TermBlade.Core.Text;

internal static class TextElements
{
  // Cursor offsets are UTF-16 indices. A requested offset inside a cluster snaps left.
  internal static int Floor(ReadOnlySpan<char> text, int offset)
  {
    if (offset <= 0) return 0;
    if (offset >= text.Length) return text.Length;
    if (char.IsAscii(text[offset]) && char.IsAscii(text[offset - 1])) return offset;
    int start = 0;
    while (start < offset)
    {
      int end = start + StringInfo.GetNextTextElementLength(text[start..]);
      if (end > offset) break;
      start = end;
    }
    return start;
  }

  internal static int Next(ReadOnlySpan<char> text, int offset) =>
      offset + StringInfo.GetNextTextElementLength(text[offset..]);
}
