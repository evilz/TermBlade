using TermBlade.Core.Ansi;
using TermBlade.Core.Buffer;
using TermBlade.Core.Input;
using TermBlade.Core.Rendering;

namespace TermBlade.Core.Renderables;

/// <summary>
/// Represents confirm renderable.
/// </summary>
public class ConfirmRenderable : Renderable
{
  /// <summary>
  /// Gets or sets the message.
  /// </summary>
  public string Message { get; set; } = "Are you sure?";
  /// <summary>
  /// Gets or sets the value.
  /// </summary>
  public bool Value { get; set; }
  /// <summary>
  /// Gets or sets the yes label.
  /// </summary>
  public string YesLabel { get; set; } = "Yes";
  /// <summary>
  /// Gets or sets the no label.
  /// </summary>
  public string NoLabel { get; set; } = "No";
  /// <summary>
  /// Gets or sets the fg.
  /// </summary>
  public string? Fg { get; set; }
  /// <summary>
  /// Gets or sets the bg.
  /// </summary>
  public string? Bg { get; set; }
  /// <summary>
  /// Gets or sets the active bg.
  /// </summary>
  public string? ActiveBg { get; set; } = "#0055aa";

  /// <summary>
  /// Confirm renderable.
  /// </summary>
  /// <param name="renderer">Host for focus and frame requests, or null for standalone rendering.</param>
  public ConfirmRenderable(CliRenderer? renderer) : base(renderer)
  {
    Focusable = true;
  }

  /// <summary>
  /// Handle key.
  /// </summary>
  /// <param name="key">The key value.</param>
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
