using TermBlade.Core.Layout;
using TermBlade.Core.Rendering;

namespace TermBlade.Core.Renderables;

/// <summary>
/// Anchors the renderable tree to the current terminal dimensions.
/// </summary>
public class RootRenderable : Renderable
{
  /// <summary>
  /// Anchors the renderable tree to the current terminal dimensions.
  /// </summary>
  /// <param name="renderer">Host that supplies the initial terminal dimensions.</param>
  public RootRenderable(CliRenderer renderer) : base(renderer)
  {
    Id = "root";
    LayoutNode.Width = LayoutDimension.Fixed(renderer.TerminalWidth);
    LayoutNode.Height = LayoutDimension.Fixed(renderer.TerminalHeight);
  }

  /// <inheritdoc />
  protected override void RenderSelf(RenderBuffer buffer, double deltaTime) { }

  /// <summary>
  /// Updates the root dimensions after a terminal resize.
  /// </summary>
  /// <param name="width">Width in terminal columns.</param>
  /// <param name="height">Height in terminal rows.</param>
  public void UpdateSize(int width, int height)
  {
    LayoutNode.Width = LayoutDimension.Fixed(width);
    LayoutNode.Height = LayoutDimension.Fixed(height);
  }
}
