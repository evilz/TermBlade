using TermBlade.Core.Ansi;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Renders the currently selected carousel item.
/// </summary>
public sealed class Carousel : RenderableComponentBase<CarouselRenderable>
{
  /// <summary>Items available in the carousel.</summary>
  [Parameter] public IReadOnlyList<string> Items { get; set; } = [];
  /// <summary>Index of the current carousel item.</summary>
  [Parameter] public int SelectedIndex { get; set; }

  /// <inheritdoc />
  protected override CarouselRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(CarouselRenderable renderable)
  {
    renderable.Items = Items;
    renderable.SelectedIndex = SelectedIndex;
  }
}
