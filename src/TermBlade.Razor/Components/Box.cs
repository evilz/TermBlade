using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Groups children inside an optional border with top and bottom titles.
/// </summary>
public sealed class Box : ContainerRenderableComponentBase<BoxRenderable>
{
  /// <summary>Background color of the box.</summary>
  [Parameter] public string BackgroundColor { get; set; } = "transparent";
  /// <summary>Whether to draw a border.</summary>
  [Parameter] public bool Border { get; set; }
  /// <summary>Border style such as single, double, rounded, heavy, dashed or ascii.</summary>
  [Parameter] public string BorderStyle { get; set; } = "single";
  /// <summary>Border line color.</summary>
  [Parameter] public string BorderColor { get; set; } = "#ffffff";
  /// <summary>Border color when focused.</summary>
  [Parameter] public string? FocusedBorderColor { get; set; }
  /// <summary>Whether to fill the box area with background color.</summary>
  [Parameter] public bool ShouldFill { get; set; } = true;
  /// <summary>Title text displayed in the top border.</summary>
  [Parameter] public string? Title { get; set; }
  /// <summary>Title alignment: left, center, or right.</summary>
  [Parameter] public string TitleAlignment { get; set; } = "left";
  /// <summary>Title text displayed in the bottom border.</summary>
  [Parameter] public string? BottomTitle { get; set; }
  /// <summary>Bottom title alignment: left, center, or right.</summary>
  [Parameter] public string BottomTitleAlignment { get; set; } = "left";

  /// <inheritdoc />
  protected override BoxRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(BoxRenderable renderable)
  {
    renderable.BackgroundColor = BackgroundColor;
    renderable.Border = Border;
    renderable.BorderStyle = BorderStyle;
    renderable.BorderColor = BorderColor;
    renderable.FocusedBorderColor = FocusedBorderColor;
    renderable.ShouldFill = ShouldFill;
    renderable.Title = Title;
    renderable.TitleAlignment = TitleAlignment;
    renderable.BottomTitle = BottomTitle;
    renderable.BottomTitleAlignment = BottomTitleAlignment;
    renderable.Focusable = Focusable ?? FocusedBorderColor != null;
  }
}
