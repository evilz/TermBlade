using TermBlade.Core.Layout;

namespace TermBlade.Tests;

public class FlexLayoutTests
{
  [Fact]
  public void Calculate_NestedPadding_ProducesChildLocalCoordinates()
  {
    var root = new FlexNode
    {
      FlexDirection = FlexDirection.Column,
      PaddingTop = 1,
      PaddingLeft = 1
    };
    var parent = new FlexNode
    {
      FlexDirection = FlexDirection.Row,
      FlexGrow = 1,
      PaddingTop = 1,
      PaddingLeft = 1,
      PaddingBottom = 1,
      PaddingRight = 1
    };
    parent.Width = LayoutDimension.Percent(100);

    var child = new FlexNode
    {
      FlexGrow = 1
    };
    child.Height = LayoutDimension.Percent(100);

    root.AddChild(parent);
    parent.AddChild(child);

    FlexLayout.Calculate(root, 80, 24);

    Assert.Equal(1, parent.ComputedX);
    Assert.Equal(1, parent.ComputedY);
    Assert.Equal(1, child.ComputedX);
    Assert.Equal(1, child.ComputedY);
    Assert.Equal(parent.ComputedHeight - 2, child.ComputedHeight);
  }

  [Theory]
  [InlineData(FlexDirection.Row, 1, 0)]
  [InlineData(FlexDirection.RowReverse, 5, 0)]
  [InlineData(FlexDirection.Column, 0, 1)]
  [InlineData(FlexDirection.ColumnReverse, 0, 5)]
  public void MarginsStayOnTheirPhysicalSide(FlexDirection direction, int x, int y)
  {
    var root = new FlexNode { FlexDirection = direction };
    var child = new FlexNode { FlexBasis = LayoutDimension.Fixed(3) };
    if (direction is FlexDirection.Row or FlexDirection.RowReverse)
    {
      child.MarginLeft = 1;
      child.MarginRight = 2;
    }
    else
    {
      child.MarginTop = 1;
      child.MarginBottom = 2;
    }
    root.AddChild(child);
    FlexLayout.Calculate(root, 10, 10);
    Assert.Equal((x, y), (child.ComputedX, child.ComputedY));
  }

  [Theory]
  [InlineData(21, 7, 10)]
  [InlineData(11, 5, 5)]
  [InlineData(6, 4, 3)]
  public void GrowthShrinkAndClampsUseFractionalSizesUntilPlacement(int width, int first, int second)
  {
    var root = new FlexNode();
    var a = new FlexNode
    {
      Width = LayoutDimension.Fixed(6),
      FlexGrow = 1,
      MinWidth = LayoutDimension.Fixed(4),
      MaxWidth = LayoutDimension.Fixed(7)
    };
    var b = new FlexNode { Width = LayoutDimension.Fixed(6), FlexGrow = 1 };
    root.AddChild(a);
    root.AddChild(b);
    FlexLayout.Calculate(root, width, 3);
    Assert.Equal((first, second, first), (a.ComputedWidth, b.ComputedWidth, b.ComputedX));
  }

  [Theory]
  [InlineData(JustifyContent.FlexStart, 0, 2)]
  [InlineData(JustifyContent.FlexEnd, 6, 8)]
  [InlineData(JustifyContent.Center, 3, 5)]
  [InlineData(JustifyContent.SpaceAround, 1, 6)]
  [InlineData(JustifyContent.SpaceBetween, 0, 8)]
  [InlineData(JustifyContent.SpaceEvenly, 2, 6)]
  public void SpacingExcludesAbsoluteNodesAndSurvivesResize(JustifyContent justify, int first, int last)
  {
    var root = new FlexNode { JustifyContent = justify, AlignItems = AlignItems.Center };
    var a = new FlexNode { Width = LayoutDimension.Fixed(2), Height = LayoutDimension.Fixed(1) };
    var b = new FlexNode { Width = LayoutDimension.Fixed(2) };
    var absolute = new FlexNode
    {
      Position = "absolute",
      Right = 1,
      Bottom = 2,
      Width = LayoutDimension.Percent(50),
      Height = LayoutDimension.Fixed(1)
    };
    root.AddChild(a);
    root.AddChild(absolute);
    root.AddChild(b);
    FlexLayout.Calculate(root, 10, 5);
    Assert.Equal((first, 2, last), (a.ComputedX, a.ComputedY, b.ComputedX));
    Assert.Equal((4, 2), (absolute.ComputedX, absolute.ComputedY));
    FlexLayout.Calculate(root, 20, 7);
    Assert.Equal((9, 4), (absolute.ComputedX, absolute.ComputedY));
    Assert.Equal(3, a.ComputedY);
  }
}
