using Microsoft.AspNetCore.Components;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Highlights one option in a keyboard-navigable list.
/// </summary>
public sealed class Select : RenderableComponentBase<SelectRenderable>
{
  /// <summary>List of selectable options.</summary>
  [Parameter] public List<SelectOption> Options { get; set; } = [];
  /// <summary>Index of the currently selected option.</summary>
  [Parameter] public int SelectedIndex { get; set; }
  /// <summary>Callback when selection changes (two-way binding).</summary>
  [Parameter] public EventCallback<int> SelectedIndexChanged { get; set; }
  /// <summary>Callback when selection changes.</summary>
  [Parameter] public EventCallback<int> OnSelectionChanged { get; set; }
  /// <summary>Callback when an item is confirmed/selected.</summary>
  [Parameter] public EventCallback<SelectOption> OnItemSelected { get; set; }
  /// <summary>Whether to show option descriptions.</summary>
  [Parameter] public bool ShowDescription { get; set; } = true;
  /// <summary>Whether to show scroll indicators.</summary>
  [Parameter] public bool ShowScrollIndicator { get; set; } = true;
  /// <summary>Background color of the selected item.</summary>
  [Parameter] public string? SelectedBg { get; set; } = "#0055aa";
  /// <summary>Text foreground color.</summary>
  [Parameter] public string? Fg { get; set; }

  /// <inheritdoc />
  protected override SelectRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void OnRenderableCreated(SelectRenderable renderable)
  {
    renderable.On("selectionChanged", data =>
    {
      var value = Convert.ToInt32(data ?? 0);
      DispatchEvent(async () =>
      {
        if (SelectedIndexChanged.HasDelegate)
          await SelectedIndexChanged.InvokeAsync(value).ConfigureAwait(false);
        if (OnSelectionChanged.HasDelegate)
          await OnSelectionChanged.InvokeAsync(value).ConfigureAwait(false);
      });
    });

    renderable.On("itemSelected", data =>
    {
      if (data is not SelectOption option)
        return;

      DispatchEvent(async () =>
      {
        if (OnItemSelected.HasDelegate)
          await OnItemSelected.InvokeAsync(option).ConfigureAwait(false);
      });
    });
  }

  /// <inheritdoc />
  protected override void ApplyParameters(SelectRenderable renderable)
  {
    renderable.Options = Options;
    renderable.SelectedIndex = SelectedIndex;
    renderable.ShowDescription = ShowDescription;
    renderable.ShowScrollIndicator = ShowScrollIndicator;
    renderable.SelectedBg = SelectedBg;
    renderable.Fg = Fg;
  }
}
