namespace TermBlade.Core.Layout;

/// <summary>Computes local coordinates for single-line flex containers and absolute children.</summary>
public static class FlexLayout
{
  /// <summary>Assigns the outer rectangle and recursively lays out descendants.</summary>
  /// <param name="root">Root of the tree to update in place.</param>
  /// <param name="containerWidth">Available terminal columns.</param>
  /// <param name="containerHeight">Available terminal rows.</param>
  public static void Calculate(FlexNode root, int containerWidth, int containerHeight)
  {
    root.ComputedX = root.ComputedY = 0;
    root.ComputedWidth = containerWidth;
    root.ComputedHeight = containerHeight;
    LayoutNode(root);
  }

  private static void LayoutNode(FlexNode node)
  {
    FlexNode[] children;
    lock (node.Children)
    {
      if (node.Children.Count == 0) return;
      children = node.Children.ToArray();
    }

    int width = Math.Max(0, node.ComputedWidth - node.PaddingLeft - node.PaddingRight);
    int height = Math.Max(0, node.ComputedHeight - node.PaddingTop - node.PaddingBottom);
    int count = 0;
    foreach (var child in children)
    {
      if (child.Position == "absolute") PlaceAbsolute(node, child, width, height);
      else children[count++] = child;
    }
    if (count == 0) return;

    var items = children.AsSpan(0, count);
    bool row = node.FlexDirection is FlexDirection.Row or FlexDirection.RowReverse;
    bool reverse = node.FlexDirection is FlexDirection.RowReverse or FlexDirection.ColumnReverse;
    int length = row ? width : height;
    int origin = row ? node.PaddingLeft : node.PaddingTop;
    var sizes = new float[count];
    float remaining = Distribute(items, sizes, length, row);
    var (offset, gap) = Spacing(node.JustifyContent, remaining, count);
    float cursor = reverse ? origin + length - offset : origin + offset;
    for (int i = 0; i < items.Length; i++)
    {
      var child = items[i];
      int before = row ? child.MarginLeft : child.MarginTop;
      int after = row ? child.MarginRight : child.MarginBottom;
      float start = reverse ? cursor - after - sizes[i] : cursor + before;
      PlaceChild(node, child, row, start, sizes[i], row ? height : width);
      cursor = reverse ? start - before - gap : start + sizes[i] + after + gap;
      LayoutNode(child);
    }
  }

  private static void PlaceAbsolute(FlexNode parent, FlexNode child, int width, int height)
  {
    child.ComputedWidth = (int)child.Width.Resolve(width);
    child.ComputedHeight = (int)child.Height.Resolve(height);
    child.ComputedX = child.Left ?? (child.Right is int right ? parent.ComputedWidth - child.ComputedWidth - right : 0);
    child.ComputedY = child.Top ?? (child.Bottom is int bottom ? parent.ComputedHeight - child.ComputedHeight - bottom : 0);
    LayoutNode(child);
  }

  private static float Distribute(ReadOnlySpan<FlexNode> items, Span<float> sizes, int length, bool row)
  {
    var (basis, margins, grow, shrink) = Measure(items, sizes, length, row);
    float free = length - margins - basis;
    float weight = free > 0 ? grow : shrink;
    float used = 0;
    for (int i = 0; i < items.Length; i++)
    {
      var child = items[i];
      float factor = free > 0 ? child.FlexGrow : child.FlexShrink;
      if (weight > 0 && factor > 0) sizes[i] += free * (factor / weight);
      float minimum = (row ? child.MinWidth : child.MinHeight).Resolve(length);
      var maximum = row ? child.MaxWidth : child.MaxHeight;
      if (maximum.Type != LayoutDimension.DimType.Auto)
        sizes[i] = Math.Min(sizes[i], maximum.Resolve(length));
      sizes[i] = Math.Max(minimum, sizes[i]);
      used += sizes[i];
    }
    return length - margins - used;
  }

  private static (float Basis, int Margins, float Grow, float Shrink) Measure(
      ReadOnlySpan<FlexNode> items, Span<float> sizes, int length, bool row)
  {
    float basis = 0, grow = 0, shrink = 0;
    int margins = 0;
    for (int i = 0; i < items.Length; i++)
    {
      var child = items[i];
      var dimension = row ? child.Width : child.Height;
      if (child.FlexBasis.Type != LayoutDimension.DimType.Auto) dimension = child.FlexBasis;
      sizes[i] = dimension.Type == LayoutDimension.DimType.Auto ? 0 : dimension.Resolve(length);
      basis += sizes[i];
      margins += row ? child.MarginLeft + child.MarginRight : child.MarginTop + child.MarginBottom;
      grow += child.FlexGrow;
      shrink += child.FlexShrink;
    }
    return (basis, margins, grow, shrink);
  }

  private static (float Offset, float Gap) Spacing(JustifyContent alignment, float free, int count) =>
      alignment switch
      {
        JustifyContent.FlexEnd => (free, 0),
        JustifyContent.Center => (free / 2, 0),
        JustifyContent.SpaceBetween when count > 1 => (0, free / (count - 1)),
        JustifyContent.SpaceAround => (free / count / 2, free / count),
        JustifyContent.SpaceEvenly => (free / (count + 1), free / (count + 1)),
        _ => (0, 0)
      };

  private static void PlaceChild(FlexNode parent, FlexNode child, bool row, float start, float size, int cross)
  {
    int origin = row ? parent.PaddingTop : parent.PaddingLeft;
    int before = row ? child.MarginTop : child.MarginLeft;
    int after = row ? child.MarginBottom : child.MarginRight;
    var dimension = row ? child.Height : child.Width;
    float extent = dimension.Type == LayoutDimension.DimType.Auto
        ? Math.Max(0, cross - before - after) : dimension.Resolve(cross);
    float position = origin + (parent.AlignItems switch
    {
      AlignItems.FlexEnd => cross - extent - after,
      AlignItems.Center => (cross - extent) / 2,
      _ => before
    });
    child.ComputedX = (int)(row ? start : position);
    child.ComputedY = (int)(row ? position : start);
    child.ComputedWidth = (int)(row ? size : extent);
    child.ComputedHeight = (int)(row ? extent : size);
  }
}
