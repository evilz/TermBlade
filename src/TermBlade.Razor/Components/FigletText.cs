using TermBlade.Core.Ansi;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Renders figlet-style text.
/// </summary>
public sealed class FigletText : RenderableComponentBase<FigletTextRenderable>
{
  /// <summary>Text to render in the selected font.</summary>
  [Parameter] public string Text { get; set; } = string.Empty;
  /// <summary>Foreground color used for text.</summary>
  [Parameter] public string? Fg { get; set; }

  /// <inheritdoc />
  protected override FigletTextRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(FigletTextRenderable renderable)
  {
    renderable.Text = Text;
    renderable.Color = Fg;
  }
}
