using TermBlade.Core.Ansi;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Renders a live progress display.
/// </summary>
public sealed class ProgressDisplay : RenderableComponentBase<ProgressDisplayRenderable>
{
  /// <summary>Completion fraction between zero and one.</summary>
  [Parameter] public double Value { get; set; }

  /// <inheritdoc />
  protected override ProgressDisplayRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(ProgressDisplayRenderable renderable) => renderable.Value = Value;
}
