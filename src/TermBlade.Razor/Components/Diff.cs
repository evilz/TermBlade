using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Compares two text versions and displays added and removed lines.
/// </summary>
public sealed class Diff : RenderableComponentBase<DiffRenderable>
{
  /// <summary>The original text for comparison.</summary>
  [Parameter] public string OldText { get; set; } = string.Empty;
  /// <summary>The modified text for comparison.</summary>
  [Parameter] public string NewText { get; set; } = string.Empty;
  /// <summary>Whether to display line numbers.</summary>
  [Parameter] public bool ShowLineNumbers { get; set; } = true;

  /// <inheritdoc />
  protected override DiffRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(DiffRenderable renderable)
  {
    renderable.OldText = OldText;
    renderable.NewText = NewText;
    renderable.ShowLineNumbers = ShowLineNumbers;
  }
}
