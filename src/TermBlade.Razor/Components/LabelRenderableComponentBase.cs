using TermBlade.Core.Ansi;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Base class for text-like components that expose common text parameters.
/// </summary>
public abstract class LabelRenderableComponentBase<TRenderable> : RenderableComponentBase<TRenderable> where TRenderable : LabelRenderable
{
  /// <summary>Text displayed by the control.</summary>
  [Parameter] public string Content { get; set; } = string.Empty;
  /// <summary>Foreground color used for text.</summary>
  [Parameter] public string? Fg { get; set; }
  /// <summary>Background color used behind text.</summary>
  [Parameter] public string? Bg { get; set; }
  /// <summary>Horizontal alignment within the available columns.</summary>
  [Parameter] public string TextAlign { get; set; } = "left";
  /// <summary>Text decorations applied to the label.</summary>
  [Parameter] public TextAttributes Attributes { get; set; } = TextAttributes.None;

  /// <inheritdoc />
  protected override void ApplyParameters(TRenderable renderable)
  {
    renderable.Content = Content;
    renderable.Fg = Fg;
    renderable.Bg = Bg;
    renderable.TextAlign = TextAlign;
    renderable.Attributes = Attributes;
  }
}
