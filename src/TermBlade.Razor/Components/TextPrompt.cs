using TermBlade.Core.Ansi;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Renders a text prompt.
/// </summary>
public sealed class TextPrompt : RenderableComponentBase<TextPromptRenderable>
{
  /// <summary>Current value displayed by the control.</summary>
  [Parameter] public string Value { get; set; } = string.Empty;
  /// <summary>Hint displayed while the value is empty.</summary>
  [Parameter] public string Placeholder { get; set; } = string.Empty;

  /// <inheritdoc />
  protected override TextPromptRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(TextPromptRenderable renderable)
  {
    renderable.Value = Value;
    renderable.Placeholder = Placeholder;
  }
}
