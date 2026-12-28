using TermBlade.Core.Ansi;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Renders a radio button.
/// </summary>
public sealed class RadioButton : RenderableComponentBase<RadioButtonRenderable>
{
  /// <summary>Whether the radio button is checked.</summary>
  [Parameter] public bool IsChecked { get; set; }
  /// <summary>Text displayed after the radio button marker.</summary>
  [Parameter] public string Label { get; set; } = string.Empty;

  /// <inheritdoc />
  protected override RadioButtonRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(RadioButtonRenderable renderable)
  {
    renderable.IsChecked = IsChecked;
    renderable.Label = Label;
  }
}
