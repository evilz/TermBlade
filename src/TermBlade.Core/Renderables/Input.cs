using TermBlade.Core.Ansi;
using TermBlade.Core.Buffer;
using TermBlade.Core.Input;
using TermBlade.Core.Text;
using TermBlade.Core.Rendering;

namespace TermBlade.Core.Renderables;

/// <summary>
/// Configures the initial text, length limit and colors of a single-line input.
/// </summary>
public class InputOptions
{
  /// <summary>
  /// Placeholder text shown when empty.
  /// </summary>
  public string? Placeholder { get; set; }
  /// <summary>
  /// Color of placeholder text.
  /// </summary>
  public string? PlaceholderColor { get; set; }
  /// <summary>
  /// Color of the text cursor.
  /// </summary>
  public string? CursorColor { get; set; }
  /// <summary>
  /// Text foreground color.
  /// </summary>
  public string? Fg { get; set; }
  /// <summary>
  /// Text background color.
  /// </summary>
  public string? Bg { get; set; }
  /// <summary>
  /// Maximum UTF-16 length. Truncation preserves grapheme boundaries.
  /// </summary>
  public int? MaxLength { get; set; }
  /// <summary>
  /// Requested horizontal extent in cells, a percentage or an automatic size.
  /// </summary>
  public object? Width { get; set; }
  /// <summary>
  /// Requested vertical extent in rows, a percentage or an automatic size.
  /// </summary>
  public object? Height { get; set; }
  /// <summary>
  /// Current text value of the input.
  /// </summary>
  public string? Value { get; set; }
}

/// <summary>
/// Edits a single line of text with a movable cursor.
/// </summary>
public class InputRenderable : Renderable
{
  /// <summary>
  /// Text in the field. MaxLength counts UTF-16 code units and truncates at grapheme boundaries.
  /// </summary>
  public string Value
  {
    get;
    set
    {
      field = MaxLength.HasValue && value.Length > MaxLength.Value ? value[..TextElements.Floor(value, MaxLength.Value)] : value;
      _cursorPos = TextElements.Floor(field, _cursorPos);
      RequestRender();
    }
  } = "";
  /// <summary>
  /// Placeholder text shown when empty.
  /// </summary>
  public string? Placeholder { get; set; }
  /// <summary>
  /// Color of placeholder text.
  /// </summary>
  public string? PlaceholderColor { get; set; }
  /// <summary>
  /// Color of the text cursor.
  /// </summary>
  public string? CursorColor { get; set; }
  /// <summary>
  /// Text foreground color.
  /// </summary>
  public string? Fg { get; set; }
  /// <summary>
  /// Text background color.
  /// </summary>
  public string? Bg { get; set; }
  /// <summary>
  /// Maximum UTF-16 length. Truncation preserves grapheme boundaries.
  /// </summary>
  public int? MaxLength { get; set; }

  private int _cursorPos = 0;

  /// <summary>
  /// Edits a single line of text with a movable cursor.
  /// </summary>
  /// <param name="renderer">Renderer responsible for scheduling frames.</param>
  /// <param name="options">Initial configuration for this instance.</param>
  public InputRenderable(CliRenderer? renderer, InputOptions? options = null) : base(renderer)
  {
    var opts = options ?? new InputOptions();
    Placeholder = opts.Placeholder;
    PlaceholderColor = opts.PlaceholderColor;
    CursorColor = opts.CursorColor;
    Fg = opts.Fg;
    Bg = opts.Bg;
    MaxLength = opts.MaxLength;
    Focusable = true;
    if (opts.Width != null) SetInitialWidth(opts.Width);
    if (opts.Height != null) SetInitialHeight(opts.Height);
    if (opts.Value != null)
    {
      Value = opts.Value;
      _cursorPos = Value.Length;
    }

    On("focused", _ => RequestRender());
    On("blurred", _ =>
    {
      Emit("change", Value);
      RequestRender();
    });
  }

  /// <summary>
  /// Processes a decoded keystroke. Handlers can prevent the default action.
  /// </summary>
  /// <param name="key">Decoded key delivered by the input dispatcher.</param>
  public override void HandleKey(KeyEvent key)
  {
    switch (key.Name)
    {
      case "return":
        Emit("enter", Value);
        Emit("change", Value);
        RequestRender();
        break;
      case "backspace":
        if (_cursorPos > 0)
        {
          int previous = TextElements.Floor(Value, _cursorPos - 1);
          var newValue = Value.Remove(previous, _cursorPos - previous);
          _cursorPos = previous;
          Value = newValue;
          Emit("input", Value);
        }
        break;
      case "delete":
        if (_cursorPos < Value.Length)
        {
          Value = Value[.._cursorPos] + Value[TextElements.Next(Value, _cursorPos)..];
          Emit("input", Value);
        }
        break;
      case "left":
        if (_cursorPos > 0) { _cursorPos = TextElements.Floor(Value, _cursorPos - 1); RequestRender(); }
        break;
      case "right":
        if (_cursorPos < Value.Length) { _cursorPos = TextElements.Next(Value, _cursorPos); RequestRender(); }
        break;
      case "home":
        _cursorPos = 0; RequestRender();
        break;
      case "end":
        _cursorPos = Value.Length; RequestRender();
        break;
      default:
        if (key.InputText is { } text && (MaxLength == null || Value.Length + text.Length <= MaxLength.Value))
        {
          var newValue = Value.Insert(_cursorPos, text);
          _cursorPos += text.Length;
          Value = newValue;
          Emit("input", Value);
        }
        break;
    }
  }

  /// <inheritdoc />
  protected override void RenderSelf(RenderBuffer buffer, double deltaTime)
  {
    int x = ScreenX, y = ScreenY, w = ComputedWidth, h = Math.Max(1, ComputedHeight);
    if (w <= 0 || h <= 0) return;

    var fg = Fg != null ? Rgba.FromCss(Fg) : Rgba.FromInts(255, 255, 255);
    var bg = Bg != null ? Rgba.FromCss(Bg) : Rgba.FromInts(30, 30, 30);

    buffer.FillRect(x, y, w, h, bg);

    if (Value.Length == 0 && Placeholder != null)
    {
      var phColor = PlaceholderColor != null ? Rgba.FromCss(PlaceholderColor) : Rgba.FromInts(100, 100, 100);
      var ph = CellBuffer.TruncateToCellWidth(Placeholder, w);
      buffer.DrawText(x, y, ph, phColor, bg);
    }
    else
    {
      var cursorBg = CursorColor != null ? Rgba.FromCss(CursorColor) : Rgba.FromInts(255, 255, 255);
      EditableLine.Draw(buffer, x, y, w, Value, Focused ? _cursorPos : -1, fg, bg, cursorBg);
    }
  }
}
