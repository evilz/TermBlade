using TermBlade.Core.Ansi;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Renders an on/off toggle switch.
/// </summary>
public sealed class ToggleSwitch : RenderableComponentBase<ToggleSwitchRenderable>
{
  /// <summary>Whether the toggle switch is on.</summary>
  [Parameter] public bool IsOn { get; set; }
  /// <summary>Text displayed after the switch.</summary>
  [Parameter] public string Label { get; set; } = string.Empty;

  /// <inheritdoc />
  protected override ToggleSwitchRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(ToggleSwitchRenderable renderable)
  {
    renderable.IsOn = IsOn;
    renderable.Label = Label;
  }
}
