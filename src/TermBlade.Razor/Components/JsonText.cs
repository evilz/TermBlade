using TermBlade.Core.Ansi;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Renders formatted JSON text.
/// </summary>
public sealed class JsonText : RenderableComponentBase<JsonTextRenderable>
{
  /// <summary>JSON source to display.</summary>
  [Parameter] public string Json { get; set; } = string.Empty;

  /// <inheritdoc />
  protected override JsonTextRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(JsonTextRenderable renderable) => renderable.SetJson(Json);
}
