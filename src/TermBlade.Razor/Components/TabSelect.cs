using Microsoft.AspNetCore.Components;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Arranges selectable tab labels along a single row.
/// </summary>
public sealed class TabSelect : RenderableComponentBase<TabSelectRenderable>
{
  /// <summary>List of tab labels.</summary>
  [Parameter] public List<string> Tabs { get; set; } = [];
  /// <summary>Index of the active tab.</summary>
  [Parameter] public int SelectedIndex { get; set; }
  /// <summary>Callback when active tab changes (two-way binding).</summary>
  [Parameter] public EventCallback<int> SelectedIndexChanged { get; set; }
  /// <summary>Callback when active tab changes.</summary>
  [Parameter] public EventCallback<int> OnTabChanged { get; set; }
  /// <summary>Foreground color of the active tab.</summary>
  [Parameter] public string? ActiveFg { get; set; }
  /// <summary>Background color of the active tab.</summary>
  [Parameter] public string? ActiveBg { get; set; }
  /// <summary>Foreground color of inactive tabs.</summary>
  [Parameter] public string? InactiveFg { get; set; }
  /// <summary>Background color of inactive tabs.</summary>
  [Parameter] public string? InactiveBg { get; set; }

  /// <inheritdoc />
  protected override TabSelectRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void OnRenderableCreated(TabSelectRenderable renderable)
  {
    renderable.On("tabChanged", data =>
    {
      var value = Convert.ToInt32(data ?? 0);
      DispatchEvent(async () =>
      {
        if (SelectedIndexChanged.HasDelegate)
          await SelectedIndexChanged.InvokeAsync(value).ConfigureAwait(false);
        if (OnTabChanged.HasDelegate)
          await OnTabChanged.InvokeAsync(value).ConfigureAwait(false);
      });
    });
  }

  /// <inheritdoc />
  protected override void ApplyParameters(TabSelectRenderable renderable)
  {
    renderable.Tabs = Tabs;
    renderable.SelectedIndex = SelectedIndex;
    renderable.ActiveFg = ActiveFg;
    renderable.ActiveBg = ActiveBg;
    renderable.InactiveFg = InactiveFg;
    renderable.InactiveBg = InactiveBg;
  }
}
