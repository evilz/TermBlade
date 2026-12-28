using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Shows how much content fits and which portion is visible.
/// </summary>
public sealed class ScrollBar : RenderableComponentBase<ScrollBarRenderable>
{
  /// <summary>Scrollbar orientation: vertical or horizontal.</summary>
  [Parameter] public string Orientation { get; set; } = "vertical";
  /// <summary>Current scroll position.</summary>
  [Parameter] public int ScrollPosition { get; set; }
  /// <summary>Total scrollable size.</summary>
  [Parameter] public int ScrollSize { get; set; } = 100;
  /// <summary>Visible viewport size.</summary>
  [Parameter] public int ViewportSize { get; set; } = 10;
  /// <summary>Track background color.</summary>
  [Parameter] public string? TrackColor { get; set; } = "#333333";
  /// <summary>Thumb indicator color.</summary>
  [Parameter] public string? ThumbColor { get; set; } = "#888888";

  /// <inheritdoc />
  protected override ScrollBarRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(ScrollBarRenderable renderable)
  {
    renderable.Orientation = Orientation;
    renderable.ScrollPosition = ScrollPosition;
    renderable.ScrollSize = ScrollSize;
    renderable.ViewportSize = ViewportSize;
    renderable.TrackColor = TrackColor;
    renderable.ThumbColor = ThumbColor;
  }
}
