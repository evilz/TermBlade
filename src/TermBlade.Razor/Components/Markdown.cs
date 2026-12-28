using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Represents markdown.
/// </summary>
public sealed class Markdown : RenderableComponentBase<MarkdownRenderable>
{
  /// <summary>The Markdown text to render.</summary>
  [Parameter] public string Content { get; set; } = string.Empty;

  /// <inheritdoc />
  protected override MarkdownRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(MarkdownRenderable renderable)
  {
    renderable.Content = Content;
  }
}
