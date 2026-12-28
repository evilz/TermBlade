using TermBlade.Core.Ansi;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Renders a horizontal rule.
/// </summary>
public sealed class Rule : LabelRenderableComponentBase<RuleRenderable>
{
  /// <summary>Line character used to draw the rule.</summary>
  [Parameter] public char RuleCharacter { get; set; } = '-';

  /// <inheritdoc />
  protected override RuleRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(RuleRenderable renderable)
  {
    base.ApplyParameters(renderable);
    renderable.RuleCharacter = RuleCharacter;
  }
}
