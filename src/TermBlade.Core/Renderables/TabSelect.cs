using TermBlade.Core.Ansi;
using TermBlade.Core.Buffer;
using TermBlade.Core.Input;
using TermBlade.Core.Layout;
using TermBlade.Core.Rendering;

namespace TermBlade.Core.Renderables;

/// <summary>
/// Arranges selectable tab labels along a single row.
/// </summary>
public class TabSelectRenderable : Renderable
{
  /// <summary>
  /// List of tab labels.
  /// </summary>
  public List<string> Tabs { get; set; } = new();
  /// <summary>
  /// Index of the active tab.
  /// </summary>
  public int SelectedIndex { get; set; } = 0;
  /// <summary>
  /// Foreground color of the active tab.
  /// </summary>
  public string? ActiveFg { get; set; }
  /// <summary>
  /// Background color of the active tab.
  /// </summary>
  public string? ActiveBg { get; set; }
  /// <summary>
  /// Foreground color of inactive tabs.
  /// </summary>
  public string? InactiveFg { get; set; }
  /// <summary>
  /// Background color of inactive tabs.
  /// </summary>
  public string? InactiveBg { get; set; }

  /// <summary>
  /// Arranges selectable tab labels along a single row.
  /// </summary>
  /// <param name="renderer">Host for focus and frame requests, or null for standalone rendering.</param>
  public TabSelectRenderable(CliRenderer? renderer) : base(renderer)
  {
    Focusable = true;
    LayoutNode.Height = LayoutDimension.Fixed(1);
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
        if (SelectedIndex > 0)
        {
          SelectedIndex--;
          Emit("tabChanged", SelectedIndex);
          RequestRender();
        }
        break;
      case "right":
        if (SelectedIndex < Tabs.Count - 1)
        {
          SelectedIndex++;
          Emit("tabChanged", SelectedIndex);
          RequestRender();
        }
        break;
    }
  }

  /// <inheritdoc />
  protected override void RenderSelf(RenderBuffer buffer, double deltaTime)
  {
    int x = ScreenX, y = ScreenY;

    var activeFg = ActiveFg != null ? Rgba.FromCss(ActiveFg) : Rgba.FromInts(255, 255, 255);
    var activeBg = ActiveBg != null ? Rgba.FromCss(ActiveBg) : Rgba.FromInts(0, 85, 170);
    var inactiveFg = InactiveFg != null ? Rgba.FromCss(InactiveFg) : Rgba.FromInts(180, 180, 180);
    var inactiveBg = InactiveBg != null ? Rgba.FromCss(InactiveBg) : Rgba.FromInts(40, 40, 40);

    int col = x;
    for (int i = 0; i < Tabs.Count; i++)
    {
      bool active = i == SelectedIndex;
      var fg = active ? activeFg : inactiveFg;
      var bg = active ? activeBg : inactiveBg;
      var label = " " + Tabs[i] + " ";
      int labelWidth = CellBuffer.GetTextWidth(label.AsSpan());
      buffer.FillRect(col, y, labelWidth, 1, bg);
      buffer.DrawText(col, y, label, fg, bg);
      col += labelWidth;
    }
  }
}
