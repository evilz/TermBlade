using TermBlade.Core.Ansi;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Renders a filesystem or URI path.
/// </summary>
public sealed class TextPath : RenderableComponentBase<TextPathRenderable>
{
  /// <summary>Path to display within the available columns.</summary>
  [Parameter] public string Path { get; set; } = string.Empty;
  /// <summary>Foreground color used for text.</summary>
  [Parameter] public string? Fg { get; set; }

  /// <inheritdoc />
  protected override TextPathRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(TextPathRenderable renderable)
  {
    renderable.Content = Path;
    renderable.Fg = Fg;
  }
}
