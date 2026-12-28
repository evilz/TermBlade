using TermBlade.Core.Ansi;
using TermBlade.Core.Layout;
using TermBlade.Core.Rendering;

namespace TermBlade.Core.Renderables;

/// <summary>
/// Supplies initial size, border, padding and alignment for a box.
/// </summary>
public class BoxOptions
{
  /// <summary>
  /// Requested horizontal extent in cells, a percentage or an automatic size.
  /// </summary>
  public object? Width { get; set; }
  /// <summary>
  /// Requested vertical extent in rows, a percentage or an automatic size.
  /// </summary>
  public object? Height { get; set; }
  /// <summary>
  /// Background color of the box.
  /// </summary>
  public string BackgroundColor { get; set; } = "transparent";
  /// <summary>
  /// Whether to draw a border.
  /// </summary>
  public bool Border { get; set; } = false;
  /// <summary>
  /// Border style such as single, double, rounded, heavy, dashed or ascii.
  /// </summary>
  public string BorderStyle { get; set; } = "single";
  /// <summary>
  /// Border line color.
  /// </summary>
  public string BorderColor { get; set; } = "#ffffff";
  /// <summary>
  /// Border color when focused.
  /// </summary>
  public string? FocusedBorderColor { get; set; }
  /// <summary>
  /// Whether to fill the box area with background color.
  /// </summary>
  public bool ShouldFill { get; set; } = true;
  /// <summary>
  /// Title text displayed in the top border.
  /// </summary>
  public string? Title { get; set; }
  /// <summary>
  /// Title alignment: left, center, or right.
  /// </summary>
  public string TitleAlignment { get; set; } = "left";
  /// <summary>
  /// Title text displayed in the bottom border.
  /// </summary>
  public string? BottomTitle { get; set; }
  /// <summary>
  /// Bottom title alignment: left, center, or right.
  /// </summary>
  public string BottomTitleAlignment { get; set; } = "left";
  /// <summary>
  /// Selects the main axis and the order in which children are placed.
  /// </summary>
  public FlexDirection FlexDirection { get; set; } = FlexDirection.Column;
  /// <summary>
  /// Positions children across the axis perpendicular to the flow.
  /// </summary>
  public AlignItems AlignItems { get; set; } = AlignItems.FlexStart;
  /// <summary>
  /// Distributes unused space along the main axis.
  /// </summary>
  public JustifyContent JustifyContent { get; set; } = JustifyContent.FlexStart;
  /// <summary>
  /// Relative share of positive free space. Zero disables growth.
  /// </summary>
  public float FlexGrow { get; set; } = 0;
  /// <summary>
  /// Cells reserved inside the top edge before placing children.
  /// </summary>
  public int PaddingTop { get; set; }
  /// <summary>
  /// Cells reserved inside the right edge before placing children.
  /// </summary>
  public int PaddingRight { get; set; }
  /// <summary>
  /// Cells reserved inside the bottom edge before placing children.
  /// </summary>
  public int PaddingBottom { get; set; }
  /// <summary>
  /// Cells reserved inside the left edge before placing children.
  /// </summary>
  public int PaddingLeft { get; set; }
}

/// <summary>
/// Groups children inside an optional border with top and bottom titles.
/// </summary>
public class BoxRenderable : Renderable
{
  /// <summary>
  /// Background color of the box.
  /// </summary>
  public string BackgroundColor { get; set; }
  /// <summary>
  /// Whether to draw a border.
  /// </summary>
  public bool Border { get; set; }
  /// <summary>
  /// Border style such as single, double, rounded, heavy, dashed or ascii.
  /// </summary>
  public string BorderStyle { get; set; }
  /// <summary>
  /// Border line color.
  /// </summary>
  public string BorderColor { get; set; }
  /// <summary>
  /// Border color when focused.
  /// </summary>
  public string? FocusedBorderColor { get; set; }
  /// <summary>
  /// Whether to fill the box area with background color.
  /// </summary>
  public bool ShouldFill { get; set; }
  /// <summary>
  /// Title text displayed in the top border.
  /// </summary>
  public string? Title { get; set; }
  /// <summary>
  /// Title alignment: left, center, or right.
  /// </summary>
  public string TitleAlignment { get; set; }
  /// <summary>
  /// Title text displayed in the bottom border.
  /// </summary>
  public string? BottomTitle { get; set; }
  /// <summary>
  /// Bottom title alignment: left, center, or right.
  /// </summary>
  public string BottomTitleAlignment { get; set; }

  /// <summary>
  /// Groups children inside an optional border with top and bottom titles.
  /// </summary>
  /// <param name="renderer">Renderer responsible for scheduling frames.</param>
  /// <param name="options">Initial configuration for this instance.</param>
  public BoxRenderable(CliRenderer? renderer, BoxOptions? options = null) : base(renderer)
  {
    var opts = options ?? new BoxOptions();
    BackgroundColor = opts.BackgroundColor;
    Border = opts.Border;
    BorderStyle = opts.BorderStyle;
    BorderColor = opts.BorderColor;
    FocusedBorderColor = opts.FocusedBorderColor;
    ShouldFill = opts.ShouldFill;
    Title = opts.Title;
    TitleAlignment = opts.TitleAlignment;
    BottomTitle = opts.BottomTitle;
    BottomTitleAlignment = opts.BottomTitleAlignment;

    LayoutNode.FlexDirection = opts.FlexDirection;
    LayoutNode.AlignItems = opts.AlignItems;
    LayoutNode.JustifyContent = opts.JustifyContent;
    LayoutNode.FlexGrow = opts.FlexGrow;
    LayoutNode.PaddingTop = opts.PaddingTop;
    LayoutNode.PaddingRight = opts.PaddingRight;
    LayoutNode.PaddingBottom = opts.PaddingBottom;
    LayoutNode.PaddingLeft = opts.PaddingLeft;

    if (opts.Width != null) SetInitialWidth(opts.Width);
    if (opts.Height != null) SetInitialHeight(opts.Height);

    if (Border)
    {
      LayoutNode.PaddingTop = Math.Max(1, LayoutNode.PaddingTop);
      LayoutNode.PaddingRight = Math.Max(1, LayoutNode.PaddingRight);
      LayoutNode.PaddingBottom = Math.Max(1, LayoutNode.PaddingBottom);
      LayoutNode.PaddingLeft = Math.Max(1, LayoutNode.PaddingLeft);
    }

    Focusable = FocusedBorderColor != null;
  }

  /// <inheritdoc />
  protected override void RenderSelf(RenderBuffer buffer, double deltaTime)
  {
    int x = ScreenX, y = ScreenY, w = ComputedWidth, h = ComputedHeight;
    if (w <= 0 || h <= 0) return;

    var bg = ParseColor(BackgroundColor);

    if (ShouldFill && bg.AlphaByte > 0)
      buffer.FillRect(x, y, w, h, bg);

    if (Border)
    {
      var borderRgba = ParseBorderColor();
      buffer.DrawBorderWithTitles(x, y, w, h, BorderStyle, borderRgba, bg,
          Title, TitleAlignment, BottomTitle, BottomTitleAlignment);
    }
  }

  private static Rgba ParseColor(string color)
  {
    if (string.IsNullOrEmpty(color) || color == "transparent")
      return Rgba.FromValues(0, 0, 0, 0);
    return Rgba.FromCss(color);
  }

  private Rgba ParseBorderColor()
  {
    var colorStr = (Focused && FocusedBorderColor != null) ? FocusedBorderColor : BorderColor;
    return ParseColor(colorStr);
  }
}
