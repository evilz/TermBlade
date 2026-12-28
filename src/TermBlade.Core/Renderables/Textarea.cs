using System.Globalization;
using TermBlade.Core.Ansi;
using TermBlade.Core.Buffer;
using TermBlade.Core.Input;
using TermBlade.Core.Rendering;
using TermBlade.Core.Text;

namespace TermBlade.Core.Renderables;

/// <summary>
/// Edits multiple lines and tracks the cursor as the viewport scrolls.
/// </summary>
public class TextareaOptions
{
  /// <summary>
  /// Text loaded into the editor before the first keystroke.
  /// </summary>
  public string? InitialValue { get; set; }
  /// <summary>
  /// Placeholder text when empty.
  /// </summary>
  public string? Placeholder { get; set; }
  /// <summary>
  /// Use "word" to wrap at whitespace and split long tokens, or "none" for horizontal scrolling.
  /// </summary>
  public string WrapMode { get; set; } = "word";
  /// <summary>
  /// Text foreground color.
  /// </summary>
  public string? Fg { get; set; }
  /// <summary>
  /// Text background color.
  /// </summary>
  public string? Bg { get; set; }
  /// <summary>
  /// Requested horizontal extent in cells, a percentage or an automatic size.
  /// </summary>
  public object? Width { get; set; }
  /// <summary>
  /// Requested vertical extent in rows, a percentage or an automatic size.
  /// </summary>
  public object? Height { get; set; }
}

/// <summary>
/// Edits multiple lines and tracks the cursor as the viewport scrolls.
/// </summary>
public class TextareaRenderable : Renderable
{
  private const string InputEvent = "input";

  private readonly EditBuffer _editBuffer = new();
  private int _scrollY = 0;

  /// <summary>
  /// The complete document. Assigning different text resets cursor and undo history.
  /// </summary>
  public string Value
  {
    get => _editBuffer.GetText();
    set
    {
      if (value == _editBuffer.GetText()) return;
      _editBuffer.SetText(value);
      _scrollY = 0;
      RequestRender();
    }
  }

  /// <summary>
  /// Placeholder text when empty.
  /// </summary>
  public string? Placeholder { get; set; }
  /// <summary>
  /// Use "word" to wrap at whitespace and split long tokens, or "none" for horizontal scrolling.
  /// </summary>
  public string WrapMode { get; set; } = "word";
  /// <summary>
  /// Text foreground color.
  /// </summary>
  public string? Fg { get; set; }
  /// <summary>
  /// Text background color.
  /// </summary>
  public string? Bg { get; set; }
  /// <summary>
  /// Whether to display the text cursor.
  /// </summary>
  public bool ShowCursor { get; set; }
  /// <summary>
  /// Color of the text cursor.
  /// </summary>
  public string? CursorColor { get; set; }
  /// <summary>
  /// Number of rows skipped above the viewport.
  /// </summary>
  public int ScrollY => _scrollY;
  /// <summary>
  /// Number of logical lines in the text.
  /// </summary>
  public int LineCount => _editBuffer.GetLineCount();
  /// <summary>
  /// Current editor position before applying scrolling offsets.
  /// </summary>
  public LogicalCursor LogicalCursor => _editBuffer.GetCursorPosition().Clone();

  /// <summary>
  /// Edits multiple lines and tracks the cursor as the viewport scrolls.
  /// </summary>
  /// <param name="renderer">Renderer responsible for scheduling frames.</param>
  /// <param name="options">Initial configuration for this instance.</param>
  public TextareaRenderable(CliRenderer? renderer, TextareaOptions? options = null) : base(renderer)
  {
    var opts = options ?? new TextareaOptions();
    Placeholder = opts.Placeholder;
    WrapMode = opts.WrapMode;
    Fg = opts.Fg;
    Bg = opts.Bg;
    if (opts.Width != null) SetInitialWidth(opts.Width);
    if (opts.Height != null) SetInitialHeight(opts.Height);
    if (opts.InitialValue != null) _editBuffer.SetText(opts.InitialValue);

    ShowCursor = true;
    Focusable = true;
    On("focused", _ => RequestRender());
    On("blurred", _ => RequestRender());
  }

  /// <summary>
  /// Processes a decoded keystroke. Handlers can prevent the default action.
  /// </summary>
  /// <param name="key">Decoded key delivered by the input dispatcher.</param>
  public override void HandleKey(KeyEvent key)
  {
    switch (key.Name)
    {
      case "up":
        _editBuffer.MoveCursorUp();
        EnsureVisible();
        RequestRender();
        break;
      case "down":
        _editBuffer.MoveCursorDown();
        EnsureVisible();
        RequestRender();
        break;
      case "left" when key.Ctrl:
      case "right" when key.Ctrl:
        var boundary = key.Name == "left" ? _editBuffer.GetPrevWordBoundary() : _editBuffer.GetNextWordBoundary();
        _editBuffer.SetCursorByOffset(boundary.Offset);
        EnsureVisible();
        RequestRender();
        break;
      case "left":
        _editBuffer.MoveCursorLeft();
        EnsureVisible();
        RequestRender();
        break;
      case "right":
        _editBuffer.MoveCursorRight();
        EnsureVisible();
        RequestRender();
        break;
      case "home":
        _editBuffer.SetCursor(_editBuffer.GetCursorPosition().Row, 0);
        EnsureVisible();
        RequestRender();
        break;
      case "end":
        var eol = _editBuffer.GetEol();
        _editBuffer.SetCursor(eol.Row, eol.Col);
        EnsureVisible();
        RequestRender();
        break;
      case "return":
        _editBuffer.InsertChar("\n");
        EnsureVisible();
        Emit(InputEvent, Value);
        RequestRender();
        break;
      case "backspace":
        _editBuffer.DeleteCharBackward();
        EnsureVisible();
        Emit(InputEvent, Value);
        RequestRender();
        break;
      case "delete":
      case "ctrl+d":
        _editBuffer.DeleteChar();
        Emit(InputEvent, Value);
        RequestRender();
        break;
      case "ctrl+z":
        _editBuffer.Undo();
        EnsureVisible();
        Emit(InputEvent, Value);
        RequestRender();
        break;
      case "ctrl+y":
        _editBuffer.Redo();
        EnsureVisible();
        Emit(InputEvent, Value);
        RequestRender();
        break;
      case "ctrl+a":
        _editBuffer.SetCursor(_editBuffer.GetCursorPosition().Row, 0);
        RequestRender();
        break;
      case "ctrl+e":
        var lineEnd = _editBuffer.GetEol();
        _editBuffer.SetCursor(lineEnd.Row, lineEnd.Col);
        RequestRender();
        break;
      case "ctrl+k":
        var cursor = _editBuffer.GetCursorPosition();
        var end = _editBuffer.GetEol();
        _editBuffer.DeleteRange(cursor.Row, cursor.Col, end.Row, end.Col);
        Emit(InputEvent, Value);
        RequestRender();
        break;
      case "ctrl+u":
        var current = _editBuffer.GetCursorPosition();
        _editBuffer.DeleteRange(current.Row, 0, current.Row, current.Col);
        Emit(InputEvent, Value);
        RequestRender();
        break;
      default:
        if (key.InputText is { } text)
        {
          _editBuffer.InsertChar(text);
          EnsureVisible();
          Emit(InputEvent, Value);
          RequestRender();
        }
        break;
    }
  }

  private void EnsureVisible()
  {
    var cursor = _editBuffer.GetCursorPosition();
    int row = cursor.Row;
    int h = Math.Max(1, ComputedHeight);
    if (row < _scrollY) _scrollY = row;
    if (row >= _scrollY + h) _scrollY = row - h + 1;
  }

  /// <inheritdoc />
  protected override void RenderSelf(RenderBuffer buffer, double deltaTime)
  {
    int x = ScreenX, y = ScreenY, w = ComputedWidth, h = ComputedHeight;
    if (w <= 0 || h <= 0) return;

    var fg = Fg != null ? Rgba.FromCss(Fg) : Rgba.FromInts(255, 255, 255);
    var bg = Bg != null ? Rgba.FromCss(Bg) : Rgba.FromInts(30, 30, 30);

    buffer.FillRect(x, y, w, h, bg);

    var document = _editBuffer.Document;
    if (document.Length == 0 && Placeholder != null)
    {
      EditableLine.Draw(buffer, x, y, w, Placeholder, -1, Rgba.FromInts(100, 100, 100), bg, default);
      return;
    }

    int wrapWidth = string.Equals(WrapMode, "word", StringComparison.OrdinalIgnoreCase) ? w : 0;
    if (document != _cachedDocument || wrapWidth != _cachedWidth)
      Reflow(document, wrapWidth);

    int offset = Math.Clamp(_editBuffer.GetCursorPosition().Offset, 0, _text.Length);
    int cursorRow = _rows.BinarySearch(offset);
    if (cursorRow < 0) cursorRow = ~cursorRow - 1;
    _scrollY = Math.Clamp(_scrollY, Math.Max(0, cursorRow - h + 1), cursorRow);
    var cursorBg = CursorColor != null ? Rgba.FromCss(CursorColor) : Rgba.FromInts(255, 255, 255);

    for (int row = 0; row < h && row + _scrollY < _rows.Count; row++)
    {
      int index = row + _scrollY;
      int start = _rows[index];
      int end = index + 1 < _rows.Count ? _rows[index + 1] : _text.Length;
      if (end > start && _text[end - 1] == '\n') end--;
      int cursor = ShowCursor && Focused && index == cursorRow ? offset - start : -1;
      EditableLine.Draw(buffer, x, y + row, w, _text.AsSpan(start, end - start), cursor, fg, bg, cursorBg);
    }
  }

  private readonly List<int> _rows = [];
  private Rope? _cachedDocument;
  private int _cachedWidth;
  private string _text = "";

  private void Reflow(Rope document, int width)
  {
    _text = document.GetText();
    _rows.Clear();
    _rows.Add(0);
    int column = 0, wordStart = 0;
    for (int i = 0; i < _text.Length;)
    {
      if (_text[i] == '\n')
      {
        _rows.Add(++i);
        wordStart = i;
        column = 0;
        continue;
      }

      if (width > 0 && column >= width && _text[i] == ' ')
      {
        wordStart = ++i;
        continue;
      }
      int length = _text[i] == '\r' ? 1 : StringInfo.GetNextTextElementLength(_text.AsSpan(i));
      int cells = CellBuffer.GraphemeWidth(_text.AsSpan(i, length));
      if (width > 0 && column + cells > width && i > _rows[^1])
      {
        int next = wordStart > _rows[^1] && !char.IsWhiteSpace(_text[i]) ? wordStart : i;
        _rows.Add(next);
        i = wordStart = next;
        column = 0;
        continue;
      }
      if (char.IsWhiteSpace(_text[i])) wordStart = i + length;
      column += cells;
      i += length;
    }
    _cachedWidth = width;
    _cachedDocument = document;
  }

  /// <inheritdoc />
  protected override void DisposeResources()
  {
    _editBuffer.Dispose();
    base.DisposeResources();
  }
}
