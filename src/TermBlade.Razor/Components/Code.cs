using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Shows a source listing with optional line numbers.
/// </summary>
public sealed class Code : RenderableComponentBase<CodeRenderable>
{
  /// <summary>The source code text to display.</summary>
  [Parameter] public string Content { get; set; } = string.Empty;
  /// <summary>Programming language for syntax highlighting (e.g. csharp, javascript).</summary>
  [Parameter] public string Language { get; set; } = string.Empty;
  /// <summary>Whether to show line numbers in the gutter.</summary>
  [Parameter] public bool ShowLineNumbers { get; set; } = true;

  /// <inheritdoc />
  protected override CodeRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(CodeRenderable renderable)
  {
    renderable.Content = Content;
    renderable.Language = Language;
    renderable.ShowLineNumbers = ShowLineNumbers;
  }
}
