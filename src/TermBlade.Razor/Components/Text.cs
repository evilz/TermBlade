using TermBlade.Core.Ansi;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Draws a string with optional wrapping and alignment.
/// </summary>
public sealed class Text : RenderableComponentBase<TextRenderable>
{
  /// <summary>The text content to display.</summary>
  [Parameter] public string Content { get; set; } = string.Empty;
  /// <summary>Foreground color as hex string (e.g. #ffffff).</summary>
  [Parameter] public string? Fg { get; set; }
  /// <summary>Background color as hex string.</summary>
  [Parameter] public string? Bg { get; set; }
  /// <summary>Text alignment: left, center, or right.</summary>
  [Parameter] public string TextAlign { get; set; } = "left";
  /// <summary>Whether to wrap text at component boundary.</summary>
  [Parameter] public bool Wrap { get; set; } = true;
  /// <summary>Text formatting: Bold, Dim, Italic, Underline, Blink, Inverse, Strikethrough.</summary>
  [Parameter] public TextAttributes Attributes { get; set; } = TextAttributes.None;

  /// <inheritdoc />
  protected override TextRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(TextRenderable renderable)
  {
    renderable.Content = Content;
    renderable.Fg = Fg;
    renderable.Bg = Bg;
    renderable.TextAlign = TextAlign;
    renderable.Wrap = Wrap;
    renderable.Attributes = Attributes;
  }
}
