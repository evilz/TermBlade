using TermBlade.Core.Ansi;
using TermBlade.Core.Buffer;
using TermBlade.Core.Input;
using TermBlade.Core.Text;
using TermBlade.Core.Rendering;

namespace TermBlade.Core.Renderables;

/// <summary>
/// Represents input options.
/// </summary>
public class InputOptions
{
  /// <summary>
  /// Gets or sets the placeholder.
  /// </summary>
  public string? Placeholder { get; set; }
  /// <summary>
  /// Gets or sets the placeholder color.
  /// </summary>
  public string? PlaceholderColor { get; set; }
  /// <summary>
  /// Gets or sets the cursor color.
  /// </summary>
  public string? CursorColor { get; set; }
  /// <summary>
  /// Gets or sets the fg.
  /// </summary>
  public string? Fg { get; set; }
  /// <summary>
  /// Gets or sets the bg.
  /// </summary>
  public string? Bg { get; set; }
  /// <summary>
  /// Gets or sets the max length.
  /// </summary>
  public int? MaxLength { get; set; }
  /// <summary>
  /// Gets or sets the width.
  /// </summary>
  public object? Width { get; set; }
  /// <summary>
  /// Gets or sets the height.
  /// </summary>
  public object? Height { get; set; }
  /// <summary>
  /// Gets or sets the value.
  /// </summary>
  public string? Value { get; set; }
}

/// <summary>
/// Represents input renderable.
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
  /// Gets or sets the placeholder.
  /// </summary>
  public string? Placeholder { get; set; }
  /// <summary>
  /// Gets or sets the placeholder color.
  /// </summary>
  public string? PlaceholderColor { get; set; }
  /// <summary>
  /// Gets or sets the cursor color.
  /// </summary>
  public string? CursorColor { get; set; }
  /// <summary>
  /// Gets or sets the fg.
  /// </summary>
  public string? Fg { get; set; }
  /// <summary>
  /// Gets or sets the bg.
  /// </summary>
  public string? Bg { get; set; }
  /// <summary>
  /// Gets or sets the max length.
  /// </summary>
  public int? MaxLength { get; set; }

  private int _cursorPos = 0;

  /// <summary>
  /// Input renderable.
  /// </summary>
  /// <param name="renderer">The renderer value.</param>
  /// <param name="options">The options value.</param>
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
  /// Handle key.
  /// </summary>
  /// <param name="key">The key value.</param>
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
