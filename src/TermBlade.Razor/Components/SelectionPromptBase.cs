using TermBlade.Core.Ansi;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Base class for selection prompt wrappers.
/// </summary>
public abstract class SelectionPromptBase<TRenderable> : RenderableComponentBase<TRenderable> where TRenderable : SelectionPromptRenderable
{
  /// <summary>Choices presented in display order.</summary>
  [Parameter] public List<SelectOption> Options { get; set; } = [];
  /// <summary>Zero-based index of the selected item.</summary>
  [Parameter] public int SelectedIndex { get; set; }

  /// <inheritdoc />
  protected override void ApplyParameters(TRenderable renderable)
  {
    renderable.Options = Options;
    renderable.SelectedIndex = SelectedIndex;
  }
}
