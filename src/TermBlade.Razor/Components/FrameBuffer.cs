using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Packs vertically adjacent pixels into terminal half blocks.
/// </summary>
public sealed class FrameBuffer : RenderableComponentBase<FrameBufferRenderable>
{
  /// <summary>Width of the pixel buffer in characters.</summary>
  [Parameter] public int PixelWidth { get; set; } = 120;
  /// <summary>Height of the pixel buffer in characters.</summary>
  [Parameter] public int PixelHeight { get; set; } = 40;
  /// <summary>Custom draw callback invoked each render frame.</summary>
  [Parameter] public Action<FrameBufferRenderable>? Draw { get; set; }

  /// <inheritdoc />
  protected override FrameBufferRenderable CreateRenderable(CliRenderer renderer) => new(renderer, PixelWidth, PixelHeight);

  /// <inheritdoc />
  protected override void ApplyParameters(FrameBufferRenderable renderable)
  {
    Draw?.Invoke(renderable);
  }
}
