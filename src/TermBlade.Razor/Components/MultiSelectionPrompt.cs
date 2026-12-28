using TermBlade.Core.Ansi;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Renders a multi-selection prompt.
/// </summary>
public sealed class MultiSelectionPrompt : RenderableComponentBase<MultiSelectionPromptRenderable>
{
  /// <summary>Choices presented in display order.</summary>
  [Parameter] public List<SelectOption> Options { get; set; } = [];
  /// <summary>Zero-based indices of the selected choices.</summary>
  [Parameter] public HashSet<int> SelectedIndices { get; set; } = [];

  /// <inheritdoc />
  protected override MultiSelectionPromptRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(MultiSelectionPromptRenderable renderable)
  {
    renderable.Options = Options;
    renderable.SelectedIndices = SelectedIndices;
  }
}
