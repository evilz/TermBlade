using TermBlade.Core.Ansi;
using TermBlade.Core.Buffer;
using System.Globalization;

namespace TermBlade.Core.Rendering;

/// <summary>
/// A fixed-size terminal grid with clipped drawing operations.
/// </summary>
public class RenderBuffer
{
  /// <summary>
  /// Number of drawable columns in the buffer.
  /// </summary>
  public int Width { get; }
  /// <summary>
  /// Number of drawable rows in the buffer.
  /// </summary>
  public int Height { get; }

  private readonly Cell[] _cells;
  internal float Opacity { get; set; } = 1;
  internal (int Left, int Top, int Right, int Bottom) Clip { get; set; }

  /// <summary>
  /// Allocate a frame filled with spaces on a black background.
  /// </summary>
  /// <param name="width">Number of terminal columns.</param>
  /// <param name="height">Number of terminal rows.</param>
  /// <exception cref="ArgumentOutOfRangeException">Dimensions must be positive and the cell count must fit in an array.</exception>
  public RenderBuffer(int width, int height)
  {
    Width = width;
    Height = height;
    Clip = (0, 0, width, height);
    _cells = new Cell[CellBuffer.ValidateSize(width, height)];
    var empty = Cell.Empty(Rgba.FromInts(0, 0, 0));
    for (int i = 0; i < _cells.Length; i++) _cells[i] = empty;
  }

  /// <summary>
  /// Replaces the drawing bounds. Pass four nulls to restore the full buffer.
  /// </summary>
  /// <param name="x">Left column.</param>
  /// <param name="y">Top row.</param>
  /// <param name="width">Number of columns, including zero for an empty clip.</param>
  /// <param name="height">Number of rows, including zero for an empty clip.</param>
  /// <exception cref="ArgumentException">Only part of the rectangle was supplied.</exception>
  /// <exception cref="ArgumentOutOfRangeException">A size is negative.</exception>
  public void SetClipRegion(int? x, int? y, int? width, int? height)
  {
    if (x == null && y == null && width == null && height == null)
    {
      Clip = (0, 0, Width, Height);
      return;
    }
    if (x == null || y == null || width == null || height == null)
      throw new ArgumentException("Supply all four clip coordinates or none.");
    if (width.Value < 0) throw new ArgumentOutOfRangeException(nameof(width));
    if (height.Value < 0) throw new ArgumentOutOfRangeException(nameof(height));
    Clip = (0, 0, Width, Height);
    IntersectClip(x.Value, y.Value, width.Value, height.Value);
  }

  internal void IntersectClip(int x, int y, int width, int height)
  {
    Clip = (Math.Max(Clip.Left, x), Math.Max(Clip.Top, y),
        (int)Math.Min(Clip.Right, (long)x + width), (int)Math.Min(Clip.Bottom, (long)y + height));
  }

  private bool InClip(int x, int y) =>
      x >= Clip.Left && x < Clip.Right && y >= Clip.Top && y < Clip.Bottom;

  private bool InBounds(int x, int y) => (uint)x < (uint)Width && (uint)y < (uint)Height;

  /// <summary>
  /// Write one cell inside the current clip. Use DrawText for wide graphemes.
  /// </summary>
  /// <param name="x">Zero-based column.</param>
  /// <param name="y">Zero-based row.</param>
  /// <param name="ch">Single character outside the surrogate range.</param>
  /// <param name="fg">Foreground color.</param>
  /// <param name="bg">Background color.</param>
  /// <param name="attrs">Text decorations applied to this cell.</param>
  /// <exception cref="ArgumentOutOfRangeException">The value is not a Unicode scalar.</exception>
  public void SetCell(int x, int y, char ch, Rgba fg, Rgba bg, TextAttributes attrs = 0)
      => SetCell(x, y, (int)ch, fg, bg, attrs);

  /// <summary>
  /// Write one cell inside the current clip. Use DrawText for wide graphemes.
  /// Control characters become U+FFFD. Zero marks a continuation cell.
  /// </summary>
  /// <param name="x">Zero-based column.</param>
  /// <param name="y">Zero-based row.</param>
  /// <param name="codepoint">Unicode scalar or zero for a continuation cell.</param>
  /// <param name="fg">Foreground color.</param>
  /// <param name="bg">Background color.</param>
  /// <param name="attrs">Text decorations applied to this cell.</param>
  /// <exception cref="ArgumentOutOfRangeException">The value is not a Unicode scalar.</exception>
  public void SetCell(int x, int y, int codepoint, Rgba fg, Rgba bg, TextAttributes attrs = 0)
  {
    if (!System.Text.Rune.IsValid(codepoint)) throw new ArgumentOutOfRangeException(nameof(codepoint));
    if (!InClip(x, y)) return;
    WriteCell(y * Width + x, new Cell { Codepoint = TerminalTextSafety.NormalizeCellCodepoint(codepoint), Fg = fg, Bg = bg, Attributes = attrs });
  }

  private void WriteCell(int index, Cell cell)
  {
    if (Opacity < 1)
    {
      var background = _cells[index].Bg;
      cell.Bg = Blend(cell.Bg, background);
      cell.Fg = Blend(cell.Fg, cell.Bg);
    }
    _cells[index] = cell;
  }

  private Rgba Blend(Rgba source, Rgba background)
  {
    if (source.AlphaByte == 0) return background;
    return Rgba.FromValues(source.RedF, source.GreenF, source.BlueF, source.AlphaF * Opacity)
        .BlendOver(background);
  }

  internal void DrawGrapheme(int x, int y, ReadOnlySpan<char> grapheme, int width,
      Rgba fg, Rgba bg, TextAttributes attrs)
  {
    if (width <= 0 || !InBounds(x, y) || !InClip(x, y)) return;
    for (int continuation = 1; continuation < width; continuation++)
      if (!InBounds(x + continuation, y) || !InClip(x + continuation, y))
        return;

    var runes = grapheme.EnumerateRunes();
    if (!runes.MoveNext()) return;
    var firstRune = runes.Current;
    var hasMultipleRunes = runes.MoveNext();
    WriteCell(y * Width + x, new Cell
    {
      Codepoint = TerminalTextSafety.ReplaceControlCodepoint(firstRune.Value),
      Grapheme = hasMultipleRunes ? grapheme.ToString() : null,
      Fg = fg,
      Bg = bg,
      Attributes = attrs,
    });
    for (int continuation = 1; continuation < width; continuation++)
      SetCell(x + continuation, y, 0, fg, bg, attrs);
  }

  /// <summary>
  /// Draw a single line, omitting graphemes that straddle the clip boundary.
  /// </summary>
  /// <param name="x">Zero-based column.</param>
  /// <param name="y">Zero-based row.</param>
  /// <param name="text">Text to draw in display order.</param>
  /// <param name="fg">Foreground color.</param>
  /// <param name="bg">Background color.</param>
  /// <param name="attrs">Text decorations applied to each visible grapheme.</param>
  public void DrawText(int x, int y, string text, Rgba fg, Rgba bg, TextAttributes attrs = 0)
  {
    DrawTextSpan(x, y, text.AsSpan(), fg, bg, attrs);
  }

  internal void DrawTextSpan(int x, int y, ReadOnlySpan<char> remaining, Rgba fg, Rgba bg, TextAttributes attrs = 0)
  {
    int col = x;
    while (!remaining.IsEmpty)
    {
      if (col >= Clip.Right) break;
      int graphemeLength = char.IsControl(remaining[0]) ? 1 : StringInfo.GetNextTextElementLength(remaining);
      var grapheme = char.IsControl(remaining[0]) ? "�".AsSpan() : remaining[..graphemeLength];
      int w = CellBuffer.GraphemeWidth(grapheme);
      if (w == 0)
      {
        remaining = remaining[graphemeLength..];
        continue;
      }
      if (w > 1 && col + w > Width) break;
      DrawGrapheme(col, y, grapheme, w, fg, bg, attrs);
      col += w;
      remaining = remaining[graphemeLength..];
    }
  }

  /// <summary>
  /// Replace the visible part of a rectangle with spaces.
  /// </summary>
  /// <param name="x">Zero-based column.</param>
  /// <param name="y">Zero-based row.</param>
  /// <param name="width">Number of terminal columns.</param>
  /// <param name="height">Number of terminal rows.</param>
  /// <param name="bg">Background color.</param>
  public void FillRect(int x, int y, int width, int height, Rgba bg)
  {
    if (width <= 0 || height <= 0) return;
    int left = Math.Max(x, Clip.Left);
    int right = (int)Math.Min((long)x + width, Clip.Right);
    if (right <= left) return;
    long bottom = Math.Min((long)y + height, Clip.Bottom);
    var empty = Cell.Empty(bg);
    for (int row = Math.Max(y, Clip.Top); row < bottom; row++)
    {
      if (Opacity >= 1) _cells.AsSpan(row * Width + left, right - left).Fill(empty);
      else
        for (int col = left; col < right; col++)
          WriteCell(row * Width + col, empty);
    }
  }

  /// <summary>
  /// Draw a rectangle outline without moving corners that fall outside the clip.
  /// </summary>
  /// <param name="x">Zero-based column.</param>
  /// <param name="y">Zero-based row.</param>
  /// <param name="width">Number of terminal columns.</param>
  /// <param name="height">Number of terminal rows.</param>
  /// <param name="style">Border style name. Unknown names select a single line.</param>
  /// <param name="color">Color of the outline.</param>
  /// <param name="bg">Background color.</param>
  public void DrawBorder(int x, int y, int width, int height, string style, Rgba color, Rgba bg)
  {
    if (width <= 0 || height <= 0) return;
    var chars = GetBorderChars(style);

    long right = (long)x + width - 1;
    long bottom = (long)y + height - 1;
    if (right < Clip.Left || bottom < Clip.Top || x >= Clip.Right || y >= Clip.Bottom) return;

    // Corners
    SetCell(x, y, chars[0], color, bg);
    if (width > 1) SetCell((int)right, y, chars[1], color, bg);
    if (height > 1) SetCell(x, (int)bottom, chars[2], color, bg);
    if (width > 1 && height > 1) SetCell((int)right, (int)bottom, chars[3], color, bg);

    // Top and bottom edges
    for (int fx = Math.Max(x + 1, Clip.Left); fx < Math.Min(right, Clip.Right); fx++)
    {
      SetCell(fx, y, chars[4], color, bg);
      if (height > 1) SetCell(fx, (int)bottom, chars[4], color, bg);
    }

    // Left and right edges
    for (int fy = Math.Max(y + 1, Clip.Top); fy < Math.Min(bottom, Clip.Bottom); fy++)
    {
      SetCell(x, fy, chars[5], color, bg);
      if (width > 1) SetCell((int)right, fy, chars[5], color, bg);
    }
  }

  /// <summary>
  /// Draws a border and fits titles into its horizontal edges.
  /// </summary>
  public void DrawBorderWithTitles(int x, int y, int width, int height, string style,
      Rgba color, Rgba bg, string? title, string titleAlign,
      string? bottomTitle, string bottomTitleAlign)
  {
    DrawBorder(x, y, width, height, style, color, bg);

    if (title != null && width > 4)
    {
      var t = CellBuffer.TruncateToCellWidth(title, width - 4);
      int titleWidth = CellBuffer.GetTextWidth(t.AsSpan());
      int tx = titleAlign switch
      {
        "center" => x + (width - titleWidth) / 2,
        "right" => x + width - titleWidth - 2,
        _ => x + 2
      };
      DrawText(tx, y, t, color, bg);
    }

    if (bottomTitle != null && width > 4 && height > 1)
    {
      var t = CellBuffer.TruncateToCellWidth(bottomTitle, width - 4);
      int titleWidth = CellBuffer.GetTextWidth(t.AsSpan());
      int tx = bottomTitleAlign switch
      {
        "center" => x + (width - titleWidth) / 2,
        "right" => x + width - titleWidth - 2,
        _ => x + 2
      };
      DrawText(tx, y + height - 1, t, color, bg);
    }
  }

  /// <summary>
  /// Returns the cell at zero-based coordinates, or null outside the buffer.
  /// </summary>
  /// <param name="x">Zero-based column.</param>
  /// <param name="y">Zero-based row.</param>
  public Cell? GetCell(int x, int y)
  {
    if (!InBounds(x, y)) return null;
    return _cells[y * Width + x];
  }

  /// <summary>
  /// Restores the drawing surface to a blank state.
  /// </summary>
  /// <param name="bg">Background color.</param>
  public void Clear(Rgba bg)
  {
    var empty = Cell.Empty(bg);
    for (int i = 0; i < _cells.Length; i++) _cells[i] = empty;
  }

  private static string GetBorderChars(string style)
  {
    if (style.Equals("double", StringComparison.OrdinalIgnoreCase)) return "╔╗╚╝═║";
    if (style.Equals("rounded", StringComparison.OrdinalIgnoreCase) || style.Equals("spf", StringComparison.OrdinalIgnoreCase)) return "╭╮╰╯─│";
    if (style.Equals("thick", StringComparison.OrdinalIgnoreCase) || style.Equals("heavy", StringComparison.OrdinalIgnoreCase)) return "┏┓┗┛━┃";
    if (style.Equals("dashed", StringComparison.OrdinalIgnoreCase)) return "┌┐└┘╌╎";
    if (style.Equals("ascii", StringComparison.OrdinalIgnoreCase)) return "++++-|";
    return "┌┐└┘─│";
  }
}
