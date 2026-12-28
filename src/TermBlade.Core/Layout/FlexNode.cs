namespace TermBlade.Core.Layout;

/// <summary>
/// Selects the flow axis and which end receives the first child.
/// </summary>
public enum FlexDirection
{
  /// <summary>Place children from left to right.</summary>
  Row,
  /// <summary>Place children from top to bottom.</summary>
  Column,
  /// <summary>Place children from right to left.</summary>
  RowReverse,
  /// <summary>Place children from bottom to top.</summary>
  ColumnReverse,
}
/// <summary>
/// Controls placement and stretching across the flow axis.
/// </summary>
public enum AlignItems
{
  /// <summary>Align at the start of the cross axis.</summary>
  FlexStart,
  /// <summary>Align at the end of the cross axis.</summary>
  FlexEnd,
  /// <summary>Center along the cross axis.</summary>
  Center,
  /// <summary>Fill the available cross axis for automatic sizes.</summary>
  Stretch,
  /// <summary>Uses start alignment on the terminal cell grid.</summary>
  Baseline,
}
/// <summary>
/// Distributes free space along the flow axis.
/// </summary>
public enum JustifyContent
{
  /// <summary>Start at the leading edge.</summary>
  FlexStart,
  /// <summary>End at the trailing edge.</summary>
  FlexEnd,
  /// <summary>Divide unused space between both ends.</summary>
  Center,
  /// <summary>Distribute unused space between siblings.</summary>
  SpaceBetween,
  /// <summary>Use half a gap at the outer edges.</summary>
  SpaceAround,
  /// <summary>Use equal gaps between children and at both ends.</summary>
  SpaceEvenly,
}

/// <summary>
/// Stores layout constraints, child order and the computed rectangle in terminal cells.
/// </summary>
public class FlexNode
{
  /// <summary>
  /// Requested horizontal extent in cells, a percentage or an automatic size.
  /// </summary>
  public LayoutDimension Width { get; set; } = LayoutDimension.Auto;
  /// <summary>
  /// Requested vertical extent in rows, a percentage or an automatic size.
  /// </summary>
  public LayoutDimension Height { get; set; } = LayoutDimension.Auto;
  /// <summary>
  /// Lower bound on the number of columns allocated during layout.
  /// </summary>
  public LayoutDimension MinWidth { get; set; } = LayoutDimension.Fixed(0);
  /// <summary>
  /// Upper bound on allocated columns when set to a fixed size or percentage.
  /// </summary>
  public LayoutDimension MaxWidth { get; set; } = LayoutDimension.Auto;
  /// <summary>
  /// Lower bound on the number of rows allocated during layout.
  /// </summary>
  public LayoutDimension MinHeight { get; set; } = LayoutDimension.Fixed(0);
  /// <summary>
  /// Upper bound on allocated rows when set to a fixed size or percentage.
  /// </summary>
  public LayoutDimension MaxHeight { get; set; } = LayoutDimension.Auto;
  /// <summary>
  /// Selects the main axis and the order in which children are placed.
  /// </summary>
  public FlexDirection FlexDirection { get; set; } = FlexDirection.Row;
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
  public float FlexGrow { get; set; } = 0f;
  /// <summary>
  /// Relative share of a space deficit. Zero prevents shrinking.
  /// </summary>
  public float FlexShrink { get; set; } = 1f;
  /// <summary>
  /// Starting size along the main axis before growth or shrinkage.
  /// </summary>
  public LayoutDimension FlexBasis { get; set; } = LayoutDimension.Auto;
  /// <summary>
  /// Determines whether this node participates in normal flow or uses absolute offsets.
  /// </summary>
  public string Position { get; set; } = "relative";
  /// <summary>
  /// Offset from the top edge when positioning an absolute child.
  /// </summary>
  public int? Top { get; set; }
  /// <summary>
  /// Offset from the left edge when positioning an absolute child.
  /// </summary>
  public int? Left { get; set; }
  /// <summary>
  /// Offset from the right edge when positioning an absolute child.
  /// </summary>
  public int? Right { get; set; }
  /// <summary>
  /// Offset from the bottom edge when positioning an absolute child.
  /// </summary>
  public int? Bottom { get; set; }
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
  /// <summary>
  /// Space outside the top edge in terminal cells.
  /// </summary>
  public int MarginTop { get; set; }
  /// <summary>
  /// Space outside the right edge in terminal cells.
  /// </summary>
  public int MarginRight { get; set; }
  /// <summary>
  /// Space outside the bottom edge in terminal cells.
  /// </summary>
  public int MarginBottom { get; set; }
  /// <summary>
  /// Space outside the left edge in terminal cells.
  /// </summary>
  public int MarginLeft { get; set; }
  /// <summary>
  /// Controls how the node handles content beyond its bounds.
  /// </summary>
  public string Overflow { get; set; } = "visible";

  /// <summary>
  /// Horizontal offset in cells after layout.
  /// </summary>
  public int ComputedX { get; internal set; }
  /// <summary>
  /// Vertical offset in rows after layout.
  /// </summary>
  public int ComputedY { get; internal set; }
  /// <summary>
  /// Number of columns assigned by the last layout pass.
  /// </summary>
  public int ComputedWidth { get; internal set; }
  /// <summary>
  /// Number of rows assigned by the last layout pass.
  /// </summary>
  public int ComputedHeight { get; internal set; }

  /// <summary>
  /// Child nodes in insertion order.
  /// </summary>
  public List<FlexNode> Children { get; } = new();

  /// <summary>
  /// Attaches a child to participate in subsequent layouts.
  /// </summary>
  public void AddChild(FlexNode child) { lock (Children) Children.Add(child); }
  /// <summary>
  /// Detaches a child from its parent.
  /// </summary>
  public void RemoveChild(FlexNode child) { lock (Children) Children.Remove(child); }

  /// <summary>
  /// Applies one inset to all four inner edges.
  /// </summary>
  /// <param name="all">Spacing in cells applied to each edge.</param>
  public void SetPadding(int all) { PaddingTop = PaddingRight = PaddingBottom = PaddingLeft = all; }
  /// <summary>
  /// Reserves the same outer spacing on all four sides.
  /// </summary>
  /// <param name="all">Spacing in cells applied to each edge.</param>
  public void SetMargin(int all) { MarginTop = MarginRight = MarginBottom = MarginLeft = all; }
}
