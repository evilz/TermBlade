using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Represents line numbers.
/// </summary>
public sealed class LineNumbers : RenderableComponentBase<LineNumbersRenderable>
{
  /// <summary>Total number of lines to display.</summary>
  [Parameter] public int LineCount { get; set; }
  /// <summary>Starting line number.</summary>
  [Parameter] public int StartLine { get; set; } = 1;
  /// <summary>Foreground color for line numbers.</summary>
  [Parameter] public string? Fg { get; set; } = "#666666";
  /// <summary>Background color.</summary>
  [Parameter] public string? Bg { get; set; }

  /// <inheritdoc />
  protected override LineNumbersRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(LineNumbersRenderable renderable)
  {
    renderable.LineCount = LineCount;
    renderable.StartLine = StartLine;
    renderable.Fg = Fg;
    renderable.Bg = Bg;
  }
}
