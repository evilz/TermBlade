using TermBlade.Core.Ansi;
using TermBlade.Core.Buffer;
using TermBlade.Core.Input;
using TermBlade.Core.Rendering;

namespace TermBlade.Core.Renderables;

/// <summary>
/// Lets the user move the cursor independently of the checked options.
/// </summary>
public class MultiSelectRenderable : Renderable
{
  /// <summary>
  /// List of selectable options.
  /// </summary>
  public List<SelectOption> Options { get; set; } = new();
  /// <summary>
  /// Set of currently selected option indices.
  /// </summary>
  public HashSet<int> SelectedIndices { get; set; } = new();
  /// <summary>
  /// Zero-based index of the option under the cursor.
  /// </summary>
  public int CursorIndex { get; set; }
  /// <summary>
  /// Whether to show option descriptions.
  /// </summary>
  public bool ShowDescription { get; set; } = true;
  /// <summary>
  /// Whether to show the scroll indicator.
  /// </summary>
  public bool ShowScrollIndicator { get; set; } = true;
  /// <summary>
  /// Background color of the cursor row.
  /// </summary>
  public string? CursorBg { get; set; } = "#333333";
  /// <summary>
  /// Background color of selected rows.
  /// </summary>
  public string? SelectedBg { get; set; } = "#0055aa";
  /// <summary>
  /// Foreground text color.
  /// </summary>
  public string? Fg { get; set; }

  private int _scrollOffset;

  /// <summary>
  /// Lets the user move the cursor independently of the checked options.
  /// </summary>
  /// <param name="renderer">Host for focus and frame requests, or null for standalone rendering.</param>
  public MultiSelectRenderable(CliRenderer? renderer) : base(renderer)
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
        if (CursorIndex > 0)
        {
          CursorIndex--;
          EnsureVisible();
          Emit("cursorChanged", CursorIndex);
          RequestRender();
        }
        break;
      case "down":
        if (CursorIndex < Options.Count - 1)
        {
          CursorIndex++;
          EnsureVisible();
          Emit("cursorChanged", CursorIndex);
          RequestRender();
        }
        break;
      case "space":
        if (CursorIndex >= 0 && CursorIndex < Options.Count)
        {
          if (!SelectedIndices.Remove(CursorIndex))
            SelectedIndices.Add(CursorIndex);
          Emit("selectionChanged", SelectedIndices.OrderBy(i => i).ToList());
          RequestRender();
        }
        break;
      case "return":
        Emit("confirmed", SelectedIndices.OrderBy(i => i).ToList());
        break;
    }
  }

  private void EnsureVisible()
  {
    int h = ComputedHeight;
    if (CursorIndex < _scrollOffset) _scrollOffset = CursorIndex;
    if (CursorIndex >= _scrollOffset + h) _scrollOffset = CursorIndex - h + 1;
  }

  /// <inheritdoc />
  protected override void RenderSelf(RenderBuffer buffer, double deltaTime)
  {
    int x = ScreenX, y = ScreenY, w = ComputedWidth, h = ComputedHeight;
    if (w <= 0 || h <= 0) return;
    NormalizeState(h);

    var fg = Fg != null ? Rgba.FromCss(Fg) : Rgba.FromInts(255, 255, 255);
    var bg = Rgba.FromInts(0, 0, 0);
    var cursorBg = CursorBg != null ? Rgba.FromCss(CursorBg) : Rgba.FromInts(51, 51, 51);
    var selBg = SelectedBg != null ? Rgba.FromCss(SelectedBg) : Rgba.FromInts(0, 85, 170);

    for (int row = 0; row < h; row++)
    {
      int idx = row + _scrollOffset;
      if (idx >= Options.Count) break;

      var opt = Options[idx];
      bool isCursor = idx == CursorIndex;
      bool isSelected = SelectedIndices.Contains(idx);
      var rowBg = isCursor ? cursorBg : bg;
      if (isSelected && !isCursor) rowBg = selBg;

      buffer.FillRect(x, y + row, w, 1, rowBg);

      var check = isSelected ? "[x] " : "[ ] ";
      var text = check + opt.Name;
      if (ShowDescription && !string.IsNullOrEmpty(opt.Description))
        text += $" - {opt.Description}";
      text = CellBuffer.TruncateToCellWidth(text, w);
      buffer.DrawText(x, y + row, text, fg, rowBg);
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

  private void NormalizeState(int height)
  {
    if (Options.Count == 0)
    {
      CursorIndex = 0;
      _scrollOffset = 0;
      SelectedIndices.RemoveWhere(i => i < 0);
      return;
    }

    CursorIndex = Math.Clamp(CursorIndex, 0, Options.Count - 1);
    _scrollOffset = Math.Clamp(_scrollOffset, 0, Math.Max(0, Options.Count - height));
    EnsureVisible();
    SelectedIndices.RemoveWhere(i => i < 0 || i >= Options.Count);
  }


}
