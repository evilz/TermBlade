using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Draws a banner with a built-in bitmap font and supports selecting part of its text.
/// </summary>
public sealed class AsciiFont : RenderableComponentBase<ASCIIFontRenderable>
{
  /// <summary>The text to render as ASCII art.</summary>
  [Parameter] public string Text { get; set; } = string.Empty;
  /// <summary>Font style: normal, block, etc.</summary>
  [Parameter] public string Font { get; set; } = "normal";
  /// <summary>Text color as hex string.</summary>
  [Parameter] public string? Color { get; set; }
  /// <summary>Background color as hex string.</summary>
  [Parameter] public string? BackgroundColor { get; set; }
  /// <summary>Selection background color.</summary>
  [Parameter] public string SelectionBg { get; set; } = "#4a5568";
  /// <summary>Selection foreground color.</summary>
  [Parameter] public string SelectionFg { get; set; } = "#ffffff";

  /// <inheritdoc />
  protected override ASCIIFontRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(ASCIIFontRenderable renderable)
  {
    renderable.Text = Text;
    renderable.Font = Font;
    renderable.Color = Color;
    renderable.BackgroundColor = BackgroundColor;
    renderable.SelectionBg = SelectionBg;
    renderable.SelectionFg = SelectionFg;
  }
}
