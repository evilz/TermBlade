using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Draws adjacent text runs with individual colors.
/// </summary>
public sealed class SegmentedText : RenderableComponentBase<SegmentedTextRenderable>
{
  /// <summary>Ordered text segments with independent foreground, background, and attributes.</summary>
  [Parameter] public IReadOnlyList<SegmentedTextSegment> Segments { get; set; } = [];
  /// <summary>Optional background fill color for the whole component.</summary>
  [Parameter] public string BackgroundColor { get; set; } = "transparent";

  /// <inheritdoc />
  protected override SegmentedTextRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(SegmentedTextRenderable renderable)
  {
    renderable.Segments = Segments;
    renderable.BackgroundColor = BackgroundColor;
  }
}
