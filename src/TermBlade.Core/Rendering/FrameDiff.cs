using System.Text;
using TermBlade.Core.Ansi;
using TermBlade.Core.Buffer;

namespace TermBlade.Core.Rendering;

// Cursor visibility and ownership of the previous frame belong to the calling renderer.
internal struct FrameDiff(StringBuilder output)
{
  private Rgba? _fg;
  private Rgba? _bg;
  private TextAttributes? _attributes;

  internal void Append(int x, int y, in Cell next, Cell? previous)
  {
    if (previous is { } current && next.Codepoint == current.Codepoint &&
        next.Grapheme == current.Grapheme && next.Fg == current.Fg &&
        next.Bg == current.Bg && next.Attributes == current.Attributes) return;

    AnsiCodes.AppendMoveTo(output, x + 1, y + 1);
    if (_attributes != next.Attributes)
    {
      output.Append(AnsiCodes.Reset);
      AnsiCodes.AppendAttributes(output, next.Attributes);
      _fg = _bg = null;
      _attributes = next.Attributes;
    }
    if (_fg != next.Fg)
    {
      AnsiCodes.AppendFgColor(output, next.Fg);
      _fg = next.Fg;
    }
    if (_bg != next.Bg)
    {
      AnsiCodes.AppendBgColor(output, next.Bg);
      _bg = next.Bg;
    }
    next.AppendTo(output);
  }
}
