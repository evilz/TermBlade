using TermBlade.Core.Ansi;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Renders a checkbox.
/// </summary>
public sealed class CheckBox : RenderableComponentBase<CheckBoxRenderable>
{
  /// <summary>Whether the checkbox is checked.</summary>
  [Parameter] public bool IsChecked { get; set; }
  /// <summary>Text displayed after the checkbox marker.</summary>
  [Parameter] public string Label { get; set; } = string.Empty;

  /// <inheritdoc />
  protected override CheckBoxRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(CheckBoxRenderable renderable)
  {
    renderable.IsChecked = IsChecked;
    renderable.Label = Label;
  }
}
