using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using TermBlade.Core.Ansi;
using TermBlade.Core.Rendering;

namespace TermBlade.Core.Renderables;

/// <summary>
/// Draws a banner with a built-in bitmap font and supports selecting part of its text.
/// </summary>
[SuppressMessage("Naming", "S101:Types should be named in PascalCase", Justification = "Public API keeps the established ASCII acronym casing.")]
[SuppressMessage("Design", "S1192:String literals should not be duplicated", Justification = "Glyph rows are intentionally repeated in this compact font data table.")]
public class ASCIIFontRenderable : Renderable
{
  /// <summary>
  /// The text to render as ASCII art.
  /// </summary>
  public string Text { get; set; } = "";
  /// <summary>
  /// Font style: normal, block, etc.
  /// </summary>
  public string Font { get; set; } = "normal";
  /// <summary>
  /// Text color as hex string.
  /// </summary>
  public string? Color { get; set; }
  /// <summary>
  /// Background color as hex string.
  /// </summary>
  public string? BackgroundColor { get; set; }
  /// <summary>
  /// Selection background color.
  /// </summary>
  public string SelectionBg { get; set; } = "#4a5568";
  /// <summary>
  /// Selection foreground color.
  /// </summary>
  public string SelectionFg { get; set; } = "#ffffff";

  private int? _selectionStart;
  private int? _selectionEnd;

  // 5x3 character patterns: each char is 3 rows of 5 chars
  private static readonly FrozenDictionary<char, string[]> Font5x3 = new Dictionary<char, string[]>()
  {
    ['A'] = new[] { " ▄▄▄ ", "█▀▀▀█", "█   █" },
    ['B'] = new[] { "█▀▀▄ ", "█▀▀▄ ", "█▄▄▀ " },
    ['C'] = new[] { " ▄▄▄▄", "█    ", " ▀▀▀▀" },
    ['D'] = new[] { "█▀▀▄ ", "█   █", "█▄▄▀ " },
    ['E'] = new[] { "█▀▀▀▀", "█▀▀  ", "█▄▄▄▄" },
    ['F'] = new[] { "█▀▀▀▀", "█▀▀  ", "█    " },
    ['G'] = new[] { " ▄▄▄▄", "█  ▄▄", " ▀▀▀█" },
    ['H'] = new[] { "█   █", "█▀▀▀█", "█   █" },
    ['I'] = new[] { "▀█▀", " █ ", "▄█▄" },
    ['J'] = new[] { "  ▄▄█", "   █ ", "▀▄▄▀ " },
    ['K'] = new[] { "█  ▄▀", "█▀▀▄ ", "█  ▀▄" },
    ['L'] = new[] { "█    ", "█    ", "█▄▄▄▄" },
    ['M'] = new[] { "█▄ ▄█", "█ ▀ █", "█   █" },
    ['N'] = new[] { "█▄  █", "█ ▀ █", "█  ▀█" },
    ['O'] = new[] { " ▄▄▄ ", "█   █", " ▀▀▀ " },
    ['P'] = new[] { "█▀▀▄ ", "█▄▄▀ ", "█    " },
    ['Q'] = new[] { " ▄▄▄ ", "█   █", " ▀▀▀█" },
    ['R'] = new[] { "█▀▀▄ ", "█▀▄  ", "█  ▀▄" },
    ['S'] = new[] { " ▄▄▄▄", " ▀▀▄▄", "▄▄▄▀ " },
    ['T'] = new[] { "▀█▀▀▀", " █   ", " █   " },
    ['U'] = new[] { "█   █", "█   █", " ▀▀▀ " },
    ['V'] = new[] { "█   █", "▀▄ ▄▀", "  ▀  " },
    ['W'] = new[] { "█   █", "█ ▄ █", "▀▄▀▄▀" },
    ['X'] = new[] { "▀▄ ▄▀", " ▀▀▀ ", "▄▀ ▀▄" },
    ['Y'] = new[] { "▀▄ ▄▀", " ▀▀  ", " █   " },
    ['Z'] = new[] { "▄▄▄▀▀", "  ▄▀ ", "▀▄▄▄▄" },
    ['0'] = new[] { " ▄▄▄ ", "█ ▄ █", " ▀▀▀ " },
    ['1'] = new[] { " ▄█ ", "  █ ", "  █ " },
    ['2'] = new[] { " ▄▄▄ ", "  ▄▄▀", "▄▄▄▄ " },
    ['3'] = new[] { "▄▄▄▄ ", "  ▀▄ ", "▄▄▄▀ " },
    ['4'] = new[] { "█  █ ", "▀▀▀█ ", "   █ " },
    ['5'] = new[] { "▄▄▄▄▄", "▀▀▀▄ ", "▄▄▄▀ " },
    ['6'] = new[] { " ▄▄▄ ", "█▀▀▄ ", " ▀▀▀ " },
    ['7'] = new[] { "▄▄▄▄▄", "  ▄▀ ", " ▀   " },
    ['8'] = new[] { " ▄▄▄ ", " ▄▄▄ ", " ▀▀▀ " },
    ['9'] = new[] { " ▄▄▄ ", " ▀▀▄█", " ▀▀▀ " },
    [' '] = new[] { "   ", "   ", "   " },
    ['!'] = new[] { " █ ", " █ ", " ▄ " },
    ['?'] = new[] { " ▄▄ ", "  ▀▀", "  ▄ " },
    ['.'] = new[] { "  ", "  ", " ▄" },
    [','] = new[] { "  ", "  ", " ▄" },
    [':'] = new[] { " ▄", "  ", " ▄" },
    ['-'] = new[] { "   ", "▄▄▄", "   " },
    ['/'] = new[] { "  ▄▀", " ▄▀ ", "▄▀  " },
  }.ToFrozenDictionary();

  private static readonly FrozenDictionary<char, string[]> TinyFont = new Dictionary<char, string[]>()
  {
    ['A'] = new[] { "A", "A", "A" },
    ['B'] = new[] { "B", "B", "B" },
    ['C'] = new[] { "C", "C", "C" },
    ['D'] = new[] { "D", "D", "D" },
    ['E'] = new[] { "E", "E", "E" },
    ['F'] = new[] { "F", "F", "F" },
    ['G'] = new[] { "G", "G", "G" },
    ['H'] = new[] { "H", "H", "H" },
    ['I'] = new[] { "I", "I", "I" },
    ['J'] = new[] { "J", "J", "J" },
    ['K'] = new[] { "K", "K", "K" },
    ['L'] = new[] { "L", "L", "L" },
    ['M'] = new[] { "M", "M", "M" },
    ['N'] = new[] { "N", "N", "N" },
    ['O'] = new[] { "O", "O", "O" },
    ['P'] = new[] { "P", "P", "P" },
    ['Q'] = new[] { "Q", "Q", "Q" },
    ['R'] = new[] { "R", "R", "R" },
    ['S'] = new[] { "S", "S", "S" },
    ['T'] = new[] { "T", "T", "T" },
    ['U'] = new[] { "U", "U", "U" },
    ['V'] = new[] { "V", "V", "V" },
    ['W'] = new[] { "W", "W", "W" },
    ['X'] = new[] { "X", "X", "X" },
    ['Y'] = new[] { "Y", "Y", "Y" },
    ['Z'] = new[] { "Z", "Z", "Z" },
    [' '] = new[] { " ", " ", " " },
    ['0'] = new[] { "0", "0", "0" },
    ['1'] = new[] { "1", "1", "1" },
    ['2'] = new[] { "2", "2", "2" },
    ['3'] = new[] { "3", "3", "3" },
    ['4'] = new[] { "4", "4", "4" },
    ['5'] = new[] { "5", "5", "5" },
    ['6'] = new[] { "6", "6", "6" },
    ['7'] = new[] { "7", "7", "7" },
    ['8'] = new[] { "8", "8", "8" },
    ['9'] = new[] { "9", "9", "9" }
  }.ToFrozenDictionary();

  private static readonly FrozenDictionary<char, string[]> ShadeFont = BuildTransformedFont('░');
  private static readonly FrozenDictionary<char, string[]> SlickFont = BuildTransformedFont('╱');
  private const int GlyphSpacing = 1;

  /// <summary>
  /// Draws a banner with a built-in bitmap font and supports selecting part of its text.
  /// </summary>
  /// <param name="renderer">Host for focus and frame requests, or null for standalone rendering.</param>
  public ASCIIFontRenderable(CliRenderer? renderer) : base(renderer) { }

  /// <summary>
  /// Tests whether a terminal position falls inside the banner.
  /// </summary>
  /// <param name="x">Horizontal coordinate in the target surface.</param>
  /// <param name="y">Vertical coordinate in the target surface.</param>
  public bool ContainsPoint(int x, int y)
      => x >= ScreenX && x < ScreenX + ComputedWidth && y >= ScreenY && y < ScreenY + ComputedHeight;

  /// <summary>
  /// Maps a displayed column to its source character index.
  /// </summary>
  /// <param name="x">Horizontal coordinate in the target surface.</param>
  public int ColumnToTextIndex(int x)
  {
    int relative = Math.Max(0, x - ScreenX);
    var font = GetFont();
    const int spacing = GlyphSpacing;
    int col = 0;
    for (int i = 0; i < Text.Length; i++)
    {
      char c = char.ToUpperInvariant(Text[i]);
      if (!font.TryGetValue(c, out var pattern))
        pattern = font.TryGetValue(' ', out var space) ? space : Font5x3[' '];
      int charWidth = pattern[0].Length + spacing;
      if (relative < col + charWidth)
        return i;
      col += charWidth;
    }
    return Text.Length;
  }

  /// <summary>
  /// Highlights the specified portion of the source text.
  /// </summary>
  /// <param name="start">Inclusive starting position.</param>
  /// <param name="end">End position of the range.</param>
  public void SetSelection(int start, int end)
  {
    _selectionStart = Math.Clamp(Math.Min(start, end), 0, Text.Length);
    _selectionEnd = Math.Clamp(Math.Max(start, end), 0, Text.Length);
    RequestRender();
  }

  /// <summary>
  /// Removes the highlight without modifying the source text.
  /// </summary>
  public void ClearSelection()
  {
    _selectionStart = null;
    _selectionEnd = null;
    RequestRender();
  }

  /// <summary>
  /// True when part of the text is selected.
  /// </summary>
  public bool HasSelection() => _selectionStart.HasValue && _selectionEnd.HasValue && _selectionEnd > _selectionStart;

  /// <summary>
  /// Returns the portion of the text covered by the current selection.
  /// </summary>
  public string GetSelectedText()
  {
    if (!HasSelection()) return "";
    return Text[_selectionStart!.Value.._selectionEnd!.Value];
  }

  /// <summary>
  /// Names accepted by the banner font selector.
  /// </summary>
  public static IReadOnlyList<string> SupportedFonts { get; } = new[] { "tiny", "block", "shade", "slick" };

  /// <inheritdoc />
  protected override void RenderSelf(RenderBuffer buffer, double deltaTime)
  {
    int x = ScreenX, y = ScreenY, w = ComputedWidth, h = ComputedHeight;
    if (w <= 0 || h <= 0) return;

    var fg = Color != null ? Rgba.FromCss(Color) : Rgba.FromInts(255, 255, 255);
    var bg = BackgroundColor != null ? Rgba.FromCss(BackgroundColor) : Rgba.FromInts(0, 0, 0, 0);
    if (BackgroundColor != null)
      buffer.FillRect(x, y, w, h, bg);

    var font = GetFont();
    int spacing = GlyphSpacing;
    int col = x;
    for (int i = 0; i < Text.Length; i++)
    {
      char c = char.ToUpperInvariant(Text[i]);
      if (!font.TryGetValue(c, out var pattern))
        pattern = font.TryGetValue(' ', out var space) ? space : Font5x3[' '];

      int charWidth = pattern[0].Length + spacing;
      if (col + charWidth > x + w) break;

      bool selected = _selectionStart.HasValue && _selectionEnd.HasValue && i >= _selectionStart.Value && i < _selectionEnd.Value;
      var charFg = selected ? Rgba.FromCss(SelectionFg) : fg;
      var charBg = selected ? Rgba.FromCss(SelectionBg) : bg;

      for (int row = 0; row < 3 && row < h; row++)
      {
        var rowStr = row < pattern.Length ? pattern[row] : "";
        buffer.DrawText(col, y + row, rowStr, charFg, charBg);
      }

      col += charWidth;
    }
  }

  private FrozenDictionary<char, string[]> GetFont()
  {
    return Font.ToLowerInvariant() switch
    {
      "tiny" => TinyFont,
      "shade" => ShadeFont,
      "slick" => SlickFont,
      _ => Font5x3
    };
  }

  private static FrozenDictionary<char, string[]> BuildTransformedFont(char fill)
  {
    var result = new Dictionary<char, string[]>(Font5x3.Count);
    foreach (var (ch, rows) in Font5x3)
    {
      result[ch] = rows.Select(row => new string(row.Select(c => c == ' ' ? ' ' : fill).ToArray())).ToArray();
    }
    return result.ToFrozenDictionary();
  }
}
