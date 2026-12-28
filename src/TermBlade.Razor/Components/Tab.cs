using TermBlade.Core.Ansi;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Renders a tab item.
/// </summary>
public sealed class Tab : RenderableComponentBase<TabRenderable>
{
  /// <summary>Text displayed by the control.</summary>
  [Parameter] public string Content { get; set; } = string.Empty;
  /// <summary>Whether the tab is selected.</summary>
  [Parameter] public bool IsSelected { get; set; }

  /// <inheritdoc />
  protected override TabRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(TabRenderable renderable)
  {
    renderable.Content = Content;
    renderable.IsSelected = IsSelected;
  }
}
