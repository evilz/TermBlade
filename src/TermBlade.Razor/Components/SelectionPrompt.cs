using TermBlade.Core.Ansi;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Renders a single-selection prompt.
/// </summary>
public sealed class SelectionPrompt : RenderableComponentBase<SelectionPromptRenderable>
{
  /// <summary>Choices presented in display order.</summary>
  [Parameter] public List<SelectOption> Options { get; set; } = [];
  /// <summary>Zero-based index of the selected item.</summary>
  [Parameter] public int SelectedIndex { get; set; }

  /// <inheritdoc />
  protected override SelectionPromptRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(SelectionPromptRenderable renderable)
  {
    renderable.Options = Options;
    renderable.SelectedIndex = SelectedIndex;
  }
}
