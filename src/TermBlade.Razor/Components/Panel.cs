using TermBlade.Core.Ansi;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Renders a bordered panel container.
/// </summary>
public sealed class Panel : ContainerRenderableComponentBase<PanelRenderable>
{
  /// <summary>Title shown above the content.</summary>
  [Parameter] public string? Title { get; set; }
  /// <summary>Color used to draw the surrounding border.</summary>
  [Parameter] public string BorderColor { get; set; } = "#ffffff";
  /// <summary>Color used to fill the component bounds.</summary>
  [Parameter] public string BackgroundColor { get; set; } = "transparent";

  /// <inheritdoc />
  protected override PanelRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(PanelRenderable renderable)
  {
    renderable.Title = Title;
    renderable.BorderColor = BorderColor;
    renderable.BackgroundColor = BackgroundColor;
  }
}
