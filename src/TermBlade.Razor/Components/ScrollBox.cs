using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Clips child content to a scrollable viewport.
/// </summary>
public sealed class ScrollBox : ContainerRenderableComponentBase<ScrollBoxRenderable>
{
  /// <summary>Horizontal scroll offset.</summary>
  [Parameter] public int ScrollX { get; set; }
  /// <summary>Vertical scroll offset.</summary>
  [Parameter] public int ScrollY { get; set; }
  /// <summary>Reserved for sticky scrolling. Set ScrollY explicitly to follow new content.</summary>
  [Parameter] public bool StickyScroll { get; set; }
  /// <summary>Whether to show the vertical scrollbar.</summary>
  [Parameter] public bool ShowVerticalScrollbar { get; set; } = true;
  /// <summary>Whether to show the horizontal scrollbar.</summary>
  [Parameter] public bool ShowHorizontalScrollbar { get; set; }
  /// <summary>Whether to draw a border.</summary>
  [Parameter] public bool Border { get; set; } = true;
  /// <summary>Border line color.</summary>
  [Parameter] public string BorderColor { get; set; } = "#7aa2f7";
  /// <summary>Fill color behind the component content.</summary>
  [Parameter] public string BackgroundColor { get; set; } = "#1a1b26";
  /// <summary>Scrollbar track color.</summary>
  [Parameter] public string TrackColor { get; set; } = "#414868";
  /// <summary>Scrollbar thumb color.</summary>
  [Parameter] public string ThumbColor { get; set; } = "#7aa2f7";
  /// <summary>Total width of scrollable content.</summary>
  [Parameter] public int ContentWidth { get; set; }
  /// <summary>Total height of scrollable content.</summary>
  [Parameter] public int ContentHeight { get; set; }

  /// <inheritdoc />
  protected override ScrollBoxRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(ScrollBoxRenderable renderable)
  {
    renderable.ScrollX = ScrollX;
    renderable.ScrollY = ScrollY;
    renderable.StickyScroll = StickyScroll;
    renderable.ShowVerticalScrollbar = ShowVerticalScrollbar;
    renderable.ShowHorizontalScrollbar = ShowHorizontalScrollbar;
    renderable.Border = Border;
    renderable.BorderColor = BorderColor;
    renderable.BackgroundColor = BackgroundColor;
    renderable.TrackColor = TrackColor;
    renderable.ThumbColor = ThumbColor;
    renderable.ContentWidth = ContentWidth;
    renderable.ContentHeight = ContentHeight;
  }
}
