using TermBlade.Core.Ansi;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Renders a focusable button.
/// </summary>
public sealed class Button : LabelRenderableComponentBase<ButtonRenderable>
{
  /// <summary>Runs when the button emits its clicked event.</summary>
  [Parameter] public EventCallback OnClick { get; set; }

  /// <inheritdoc />
  protected override ButtonRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void OnRenderableCreated(ButtonRenderable renderable)
  {
    renderable.On("clicked", _ => DispatchEvent(OnClick.InvokeAsync));
  }
}
