using TermBlade.Core.Console;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Displays recent log messages over the terminal content.
/// </summary>
public sealed class ConsoleOverlay : RenderableComponentBase<TermBlade.Core.Console.ConsoleOverlay>
{
  /// <summary>Position of the overlay: TopLeft, TopRight, BottomLeft, BottomRight.</summary>
  [Parameter] public OverlayPosition Position { get; set; } = OverlayPosition.BottomRight;
  /// <summary>Maximum number of visible log lines.</summary>
  [Parameter] public int MaxLines { get; set; } = 10;
  /// <summary>Maximum width of the overlay in characters.</summary>
  [Parameter] public int MaxWidth { get; set; } = 60;
  /// <summary>Pre-populated log lines.</summary>
  [Parameter] public IReadOnlyList<string>? Lines { get; set; }

  /// <inheritdoc />
  protected override TermBlade.Core.Console.ConsoleOverlay CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(TermBlade.Core.Console.ConsoleOverlay renderable)
  {
    renderable.Position = Position;
    renderable.MaxLines = MaxLines;
    renderable.MaxWidth = MaxWidth;
    renderable.ZIndex = ZIndex ?? 1000;
    if (Lines == null)
      return;

    renderable.Clear();
    foreach (var line in Lines)
      renderable.AddLine(line);
  }
}
