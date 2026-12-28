using TermBlade.Core.Ansi;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Renders a numeric up/down control.
/// </summary>
public sealed class NumericUpDown : RenderableComponentBase<NumericUpDownRenderable>
{
  /// <summary>Current numeric value.</summary>
  [Parameter] public double Value { get; set; }
  /// <summary>Amount added or removed by keyboard interaction.</summary>
  [Parameter] public double Step { get; set; } = 1;

  /// <inheritdoc />
  protected override NumericUpDownRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(NumericUpDownRenderable renderable)
  {
    renderable.Value = Value;
    renderable.Step = Step;
  }
}
