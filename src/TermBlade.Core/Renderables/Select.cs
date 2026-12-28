using TermBlade.Core.Ansi;
using TermBlade.Core.Buffer;
using TermBlade.Core.Input;
using TermBlade.Core.Rendering;

namespace TermBlade.Core.Renderables;

/// <summary>
/// Pairs a displayed choice with an optional application value.
/// </summary>
public class SelectOption
{
  /// <summary>
  /// Label shown in the list of choices.
  /// </summary>
  public string Name { get; set; } = "";
  /// <summary>
  /// Additional details shown when descriptions are enabled.
  /// </summary>
  public string? Description { get; set; }
  /// <summary>
  /// Application data returned with this choice.
  /// </summary>
  public object? Value { get; set; }
}

/// <summary>
/// Highlights one option in a keyboard-navigable list.
/// </summary>
public class SelectRenderable : Renderable
{
  /// <summary>
  /// List of selectable options.
  /// </summary>
  public List<SelectOption> Options { get; set; } = new();
  /// <summary>
  /// Index of the currently selected option.
  /// </summary>
  public int SelectedIndex { get; set; } = 0;
  /// <summary>
  /// Whether to show option descriptions.
  /// </summary>
  public bool ShowDescription { get; set; } = true;
  /// <summary>
  /// Whether to show scroll indicators.
  /// </summary>
  public bool ShowScrollIndicator { get; set; } = true;
  /// <summary>
  /// Background color of the selected item.
  /// </summary>
  public string? SelectedBg { get; set; } = "#0055aa";
  /// <summary>
  /// Text foreground color.
  /// </summary>
  public string? Fg { get; set; }

  private int _scrollOffset = 0;

  /// <summary>
  /// Highlights one option in a keyboard-navigable list.
  /// </summary>
  /// <param name="renderer">Host for focus and frame requests, or null for standalone rendering.</param>
  public SelectRenderable(CliRenderer? renderer) : base(renderer)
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
      case "up":
        if (SelectedIndex > 0)
        {
          SelectedIndex--;
          EnsureVisible();
          Emit("selectionChanged", SelectedIndex);
          RequestRender();
        }
        break;
      case "down":
        if (SelectedIndex < Options.Count - 1)
        {
          SelectedIndex++;
          EnsureVisible();
          Emit("selectionChanged", SelectedIndex);
          RequestRender();
        }
        break;
      case "return":
        if (SelectedIndex < Options.Count)
          Emit("itemSelected", Options[SelectedIndex]);
        break;
    }
  }

  private void EnsureVisible()
  {
    int h = ComputedHeight;
    if (SelectedIndex < _scrollOffset) _scrollOffset = SelectedIndex;
    if (SelectedIndex >= _scrollOffset + h) _scrollOffset = SelectedIndex - h + 1;
  }

  /// <inheritdoc />
  protected override void RenderSelf(RenderBuffer buffer, double deltaTime)
  {
    int x = ScreenX, y = ScreenY, w = ComputedWidth, h = ComputedHeight;
    if (w <= 0 || h <= 0) return;

    var fg = Fg != null ? Rgba.FromCss(Fg) : Rgba.FromInts(255, 255, 255);
    var bg = Rgba.FromInts(0, 0, 0);
    var selBg = SelectedBg != null ? Rgba.FromCss(SelectedBg) : Rgba.FromInts(0, 85, 170);

    for (int row = 0; row < h; row++)
    {
      int idx = row + _scrollOffset;
      if (idx >= Options.Count) break;

      var opt = Options[idx];
      bool isSelected = idx == SelectedIndex;
      var rowBg = isSelected ? selBg : bg;

      buffer.FillRect(x, y + row, w, 1, rowBg);

      var name = CellBuffer.TruncateToCellWidth(opt.Name, w - 2);
      var prefix = isSelected ? "▶ " : "  ";
      buffer.DrawText(x, y + row, prefix + name, fg, rowBg);
    }

    if (ShowScrollIndicator && Options.Count > h)
    {
      int scrollX = x + w - 1;
      float ratio = (float)_scrollOffset / (Options.Count - h);
      int thumbY = (int)(ratio * (h - 1));
      for (int row = 0; row < h; row++)
      {
        var trackBg = Rgba.FromInts(40, 40, 40);
        buffer.SetCell(scrollX, y + row, '│', Rgba.FromInts(80, 80, 80), trackBg);
      }
      buffer.SetCell(scrollX, y + thumbY, '█', Rgba.FromInts(150, 150, 150), Rgba.FromInts(40, 40, 40));
    }
  }
}
