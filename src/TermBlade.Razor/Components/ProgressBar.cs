using TermBlade.Core.Ansi;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Renders a progress bar.
/// </summary>
public sealed class ProgressBar : RenderableComponentBase<ProgressBarRenderable>
{
  /// <summary>Completion fraction between zero and one.</summary>
  [Parameter] public double Value { get; set; }

  /// <inheritdoc />
  protected override ProgressBarRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(ProgressBarRenderable renderable) => renderable.Value = Value;
}
