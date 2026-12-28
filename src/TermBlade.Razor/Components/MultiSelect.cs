using Microsoft.AspNetCore.Components;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Lets the user move the cursor independently of the checked options.
/// </summary>
public sealed class MultiSelect : RenderableComponentBase<MultiSelectRenderable>
{
  /// <summary>List of selectable options.</summary>
  [Parameter] public List<SelectOption> Options { get; set; } = [];
  /// <summary>Set of currently selected option indices.</summary>
  [Parameter] public HashSet<int> SelectedIndices { get; set; } = [];
  /// <summary>Callback when selection changes (two-way binding).</summary>
  [Parameter] public EventCallback<HashSet<int>> SelectedIndicesChanged { get; set; }
  /// <summary>Callback when selection changes.</summary>
  [Parameter] public EventCallback<HashSet<int>> OnSelectionChanged { get; set; }
  /// <summary>Callback when the user presses Enter to confirm.</summary>
  [Parameter] public EventCallback<HashSet<int>> OnConfirmed { get; set; }
  /// <summary>Whether to show option descriptions.</summary>
  [Parameter] public bool ShowDescription { get; set; } = true;
  /// <summary>Whether to show the scroll indicator.</summary>
  [Parameter] public bool ShowScrollIndicator { get; set; } = true;
  /// <summary>Background color of the cursor row.</summary>
  [Parameter] public string? CursorBg { get; set; } = "#333333";
  /// <summary>Background color of selected rows.</summary>
  [Parameter] public string? SelectedBg { get; set; } = "#0055aa";
  /// <summary>Foreground text color.</summary>
  [Parameter] public string? Fg { get; set; }

  /// <inheritdoc />
  protected override MultiSelectRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void OnRenderableCreated(MultiSelectRenderable renderable)
  {
    renderable.On("selectionChanged", data =>
    {
      if (data is not List<int> indices) return;
      DispatchEvent(async () =>
      {
        var indexSet = new HashSet<int>(indices);
        if (SelectedIndicesChanged.HasDelegate)
          await SelectedIndicesChanged.InvokeAsync(indexSet).ConfigureAwait(false);
        if (OnSelectionChanged.HasDelegate)
          await OnSelectionChanged.InvokeAsync(indexSet).ConfigureAwait(false);
      });
    });

    renderable.On("confirmed", data =>
    {
      if (data is not List<int> indices) return;
      DispatchEvent(async () =>
      {
        var indexSet = new HashSet<int>(indices);
        if (OnConfirmed.HasDelegate)
          await OnConfirmed.InvokeAsync(indexSet).ConfigureAwait(false);
      });
    });
  }

  /// <inheritdoc />
  protected override void ApplyParameters(MultiSelectRenderable renderable)
  {
    renderable.Options = Options;
    renderable.SelectedIndices = SelectedIndices;
    renderable.ShowDescription = ShowDescription;
    renderable.ShowScrollIndicator = ShowScrollIndicator;
    renderable.CursorBg = CursorBg;
    renderable.SelectedBg = SelectedBg;
    renderable.Fg = Fg;
  }
}
