using TermBlade.Core.Ansi;
using TermBlade.Core.Buffer;
using TermBlade.Core.Input;
using TermBlade.Core.Rendering;

namespace TermBlade.Core.Renderables;

/// <summary>
/// Presents two labeled choices and highlights the current answer.
/// </summary>
public class ConfirmRenderable : Renderable
{
  /// <summary>
  /// The confirmation message to display.
  /// </summary>
  public string Message { get; set; } = "Are you sure?";
  /// <summary>
  /// Current selection (true = Yes, false = No).
  /// </summary>
  public bool Value { get; set; }
  /// <summary>
  /// Label for the affirmative button.
  /// </summary>
  public string YesLabel { get; set; } = "Yes";
  /// <summary>
  /// Label for the negative button.
  /// </summary>
  public string NoLabel { get; set; } = "No";
  /// <summary>
  /// Foreground color.
  /// </summary>
  public string? Fg { get; set; }
  /// <summary>
  /// Background color.
  /// </summary>
  public string? Bg { get; set; }
  /// <summary>
  /// Background color of the active button.
  /// </summary>
  public string? ActiveBg { get; set; } = "#0055aa";

  /// <summary>
  /// Presents two labeled choices and highlights the current answer.
  /// </summary>
  /// <param name="renderer">Host for focus and frame requests, or null for standalone rendering.</param>
  public ConfirmRenderable(CliRenderer? renderer) : base(renderer)
  {
    Focusable = true;
  }

  /// <summary>
  /// Processes a decoded keystroke. Handlers can prevent the default action.
  /// </summary>
  /// <param name="key">Decoded key delivered by the input dispatcher.</param>
  public override void HandleKey(KeyEvent key)
  {
    switch (key.Name)
    {
      case "left":
      case "right":
      case "tab":
        Value = !Value;
        Emit("valueChanged", Value);
        RequestRender();
        break;
      case "y":
        Value = true;
        Emit("valueChanged", Value);
        Emit("confirmed", Value);
        RequestRender();
        break;
      case "n":
        Value = false;
        Emit("valueChanged", Value);
        Emit("confirmed", Value);
        RequestRender();
        break;
      case "return":
        Emit("confirmed", Value);
        break;
    }
  }

  /// <inheritdoc />
  protected override void RenderSelf(RenderBuffer buffer, double deltaTime)
  {
    int x = ScreenX, y = ScreenY, w = ComputedWidth, h = ComputedHeight;
    if (w <= 0 || h <= 0) return;

    var fg = Fg != null ? Rgba.FromCss(Fg) : Rgba.FromInts(255, 255, 255);
    var bg = Bg != null ? Rgba.FromCss(Bg) : Rgba.FromInts(0, 0, 0);
    var activeBg = ActiveBg != null ? Rgba.FromCss(ActiveBg) : Rgba.FromInts(0, 85, 170);

    buffer.FillRect(x, y, w, h, bg);

    // Draw message
    var msg = CellBuffer.TruncateToCellWidth(Message, w);
    buffer.DrawText(x, y, msg, fg, bg);

    // Draw Yes/No buttons on the next row
    if (h > 1)
    {
      var yesBg = Value ? activeBg : bg;
      var noBg = !Value ? activeBg : bg;

      var yesText = $" {YesLabel} ";
      var noText = $" {NoLabel} ";
      var yesClipped = CellBuffer.TruncateToCellWidth(yesText, w);
      var yesWidth = CellBuffer.GetTextWidth(yesClipped.AsSpan());

      if (!string.IsNullOrEmpty(yesClipped))
        buffer.DrawText(x, y + 1, yesClipped, fg, yesBg);

      int noX = x + yesWidth;
      int noMaxWidth = w - yesWidth;
      if (noMaxWidth > 1)
      {
        noX += 1;
        noMaxWidth -= 1;
      }

      if (noMaxWidth > 0)
      {
        var noClipped = CellBuffer.TruncateToCellWidth(noText, noMaxWidth);
        if (!string.IsNullOrEmpty(noClipped))
          buffer.DrawText(noX, y + 1, noClipped, fg, noBg);
      }
    }
  }


}
