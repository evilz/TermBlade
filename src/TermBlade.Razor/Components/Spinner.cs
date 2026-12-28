using Microsoft.AspNetCore.Components;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Cycles through frames while work is pending and replaces them with a completion message.
/// </summary>
public sealed class Spinner : RenderableComponentBase<SpinnerRenderable>
{
  /// <summary>Text displayed next to the spinner.</summary>
  [Parameter] public string Title { get; set; } = "";
  /// <summary>Array of spinner frame characters.</summary>
  [Parameter] public string[]? Frames { get; set; }
  /// <summary>Seconds between frame advances.</summary>
  [Parameter] public double Interval { get; set; } = 0.08;
  /// <summary>Foreground color for the title text.</summary>
  [Parameter] public string? Fg { get; set; }
  /// <summary>Fill color behind the component content.</summary>
  [Parameter] public string? Bg { get; set; }
  /// <summary>Color of the spinner character.</summary>
  [Parameter] public string? SpinnerColor { get; set; }
  /// <summary>Whether the spinner is active.</summary>
  [Parameter] public bool IsSpinning { get; set; } = true;
  /// <summary>Text shown when spinning stops. Defaults to ✔ + Title.</summary>
  [Parameter] public string? CompletedText { get; set; }

  /// <inheritdoc />
  protected override SpinnerRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(SpinnerRenderable renderable)
  {
    renderable.Title = Title;
    if (Frames != null)
      renderable.Frames = Frames;
    renderable.Interval = Interval;
    renderable.Fg = Fg;
    renderable.Bg = Bg;
    renderable.SpinnerColor = SpinnerColor;
    renderable.IsSpinning = IsSpinning;
    renderable.CompletedText = CompletedText;
  }
}
