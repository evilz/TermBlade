using TermBlade.Core.Events;
using TermBlade.Core.Input;
using TermBlade.Core.Layout;
using TermBlade.Core.Rendering;

namespace TermBlade.Core.Renderables;

/// <summary>
/// Represents renderable.
/// </summary>
public abstract class Renderable : EventEmitter
{
  private static int _idSeq;

  /// <summary>
  /// Gets or sets the id.
  /// </summary>
  public string Id { get; set; }
  /// <summary>
  /// Gets the layout node.
  /// </summary>
  public FlexNode LayoutNode { get; } = new();

  /// <summary>
  /// Flex direction.
  /// </summary>
  public virtual FlexDirection FlexDirection { get => LayoutNode.FlexDirection; set => LayoutNode.FlexDirection = value; }
  /// <summary>
  /// Align items.
  /// </summary>
  public virtual AlignItems AlignItems { get => LayoutNode.AlignItems; set => LayoutNode.AlignItems = value; }
  /// <summary>
  /// Justify content.
  /// </summary>
  public virtual JustifyContent JustifyContent { get => LayoutNode.JustifyContent; set => LayoutNode.JustifyContent = value; }
  /// <summary>
  /// Flex grow.
  /// </summary>
  public virtual float FlexGrow { get => LayoutNode.FlexGrow; set => LayoutNode.FlexGrow = value; }
  /// <summary>
  /// Flex shrink.
  /// </summary>
  public virtual float FlexShrink { get => LayoutNode.FlexShrink; set => LayoutNode.FlexShrink = value; }
  /// <summary>
  /// Position.
  /// </summary>
  public virtual string Position { get => LayoutNode.Position; set => LayoutNode.Position = value; }
  /// <summary>
  /// Top.
  /// </summary>
  public virtual int? Top { get => LayoutNode.Top; set => LayoutNode.Top = value; }
  /// <summary>
  /// Left.
  /// </summary>
  public virtual int? Left { get => LayoutNode.Left; set => LayoutNode.Left = value; }
  /// <summary>
  /// Right.
  /// </summary>
  public virtual int? Right { get => LayoutNode.Right; set => LayoutNode.Right = value; }
  /// <summary>
  /// Bottom.
  /// </summary>
  public virtual int? Bottom { get => LayoutNode.Bottom; set => LayoutNode.Bottom = value; }
  /// <summary>
  /// Padding top.
  /// </summary>
  public virtual int PaddingTop { get => LayoutNode.PaddingTop; set => LayoutNode.PaddingTop = value; }
  /// <summary>
  /// Padding right.
  /// </summary>
  public virtual int PaddingRight { get => LayoutNode.PaddingRight; set => LayoutNode.PaddingRight = value; }
  /// <summary>
  /// Padding bottom.
  /// </summary>
  public virtual int PaddingBottom { get => LayoutNode.PaddingBottom; set => LayoutNode.PaddingBottom = value; }
  /// <summary>
  /// Padding left.
  /// </summary>
  public virtual int PaddingLeft { get => LayoutNode.PaddingLeft; set => LayoutNode.PaddingLeft = value; }
  /// <summary>
  /// Margin top.
  /// </summary>
  public virtual int MarginTop { get => LayoutNode.MarginTop; set => LayoutNode.MarginTop = value; }
  /// <summary>
  /// Margin right.
  /// </summary>
  public virtual int MarginRight { get => LayoutNode.MarginRight; set => LayoutNode.MarginRight = value; }
  /// <summary>
  /// Margin bottom.
  /// </summary>
  public virtual int MarginBottom { get => LayoutNode.MarginBottom; set => LayoutNode.MarginBottom = value; }
  /// <summary>
  /// Margin left.
  /// </summary>
  public virtual int MarginLeft { get => LayoutNode.MarginLeft; set => LayoutNode.MarginLeft = value; }

  /// <summary>
  /// Gets the set width.
  /// </summary>
  public virtual void SetWidth(object? value) => LayoutNode.Width = LayoutDimension.Parse(value);
  /// <summary>
  /// Gets the set height.
  /// </summary>
  public virtual void SetHeight(object? value) => LayoutNode.Height = LayoutDimension.Parse(value);
  /// <summary>Parses the initial width before the first layout pass.</summary>
  protected void SetInitialWidth(object? value) => LayoutNode.Width = LayoutDimension.Parse(value);
  /// <summary>Parses the initial height before the first layout pass.</summary>
  protected void SetInitialHeight(object? value) => LayoutNode.Height = LayoutDimension.Parse(value);

  /// <summary>
  /// Gets the x.
  /// </summary>
  public int X => LayoutNode.ComputedX;
  /// <summary>
  /// Gets the y.
  /// </summary>
  public int Y => LayoutNode.ComputedY;
  /// <summary>
  /// Gets the computed width.
  /// </summary>
  public int ComputedWidth => LayoutNode.ComputedWidth;
  /// <summary>
  /// Gets the computed height.
  /// </summary>
  public int ComputedHeight => LayoutNode.ComputedHeight;

  /// <summary>
  /// Gets or sets the screen x.
  /// </summary>
  public int ScreenX { get; internal set; }
  /// <summary>
  /// Gets or sets the screen y.
  /// </summary>
  public int ScreenY { get; internal set; }

  /// <summary>
  /// Higher indices paint later. Equal indices preserve insertion order.
  /// </summary>
  public int ZIndex
  {
    get;
    set
    {
      if (field == value) return;
      field = value;
      if (Parent is { } parent)
        lock (parent._children) parent._renderOrder = null;
    }
  }
  /// <summary>
  /// Gets or sets the visible.
  /// </summary>
  public bool Visible { get; set; } = true;
  /// <summary>
  /// Multiplies the opacity of each draw in this subtree. Zero skips painting and one preserves native colors.
  /// </summary>
  /// <exception cref="ArgumentOutOfRangeException">The value is nonfinite or outside [0, 1].</exception>
  public float Opacity
  {
    get;
    set
    {
      if (!float.IsFinite(value) || value is < 0 or > 1)
        throw new ArgumentOutOfRangeException(nameof(value));
      field = value;
    }
  } = 1f;
  /// <summary>
  /// Gets or sets the focusable.
  /// </summary>
  public bool Focusable { get; set; } = false;
  /// <summary>
  /// Gets or sets the focused.
  /// </summary>
  public bool Focused { get; private set; } = false;

  /// <summary>
  /// Gets or sets the parent.
  /// </summary>
  public Renderable? Parent { get; private set; }
  /// <summary>Host that receives focus and frame requests, or null for standalone rendering.</summary>
  protected CliRenderer? Renderer { get; private set; }

  private readonly List<Renderable> _children = new();
  private volatile Renderable[]? _renderOrder = [];

  /// <summary>Creates a layout node and assigns an initial identifier.</summary>
  protected Renderable(CliRenderer? renderer = null)
  {
    Id = $"renderable_{Interlocked.Increment(ref _idSeq)}";
    Renderer = renderer;
  }

  /// <summary>
  /// Add.
  /// </summary>
  /// <param name="child">The child value.</param>
  public void Add(Renderable child)
  {
    ArgumentNullException.ThrowIfNull(child);
    lock (_children)
    {
      child.Parent = this;
      child.Renderer = Renderer;
      _children.Add(child);
      _renderOrder = null;
      LayoutNode.AddChild(child.LayoutNode);
    }
  }

  /// <summary>
  /// Remove.
  /// </summary>
  /// <param name="id">The id value.</param>
  public void Remove(string id)
  {
    lock (_children)
    {
      var child = _children.FirstOrDefault(c => c.Id == id);
      if (child == null) return;
      child.Parent = null;
      _children.Remove(child);
      _renderOrder = null;
      LayoutNode.RemoveChild(child.LayoutNode);
    }
  }

  /// <summary>
  /// Returns a copy of the child list in insertion order.
  /// </summary>
  public List<Renderable> GetChildren()
  {
    lock (_children) return new(_children);
  }

  /// <summary>
  /// Focus.
  /// </summary>
  public void Focus()
  {
    if (Focused) return;
    Renderer?.OnRenderableFocused(this);
    Focused = true;
    Emit("focused");
  }

  /// <summary>
  /// Blur.
  /// </summary>
  public void Blur()
  {
    if (!Focused) return;
    Renderer?.OnRenderableBlurred(this);
    Focused = false;
    Emit("blurred");
  }

  /// <summary>
  /// Handle key.
  /// </summary>
  /// <param name="key">The key value.</param>
  public virtual void HandleKey(KeyEvent key) { }
  /// <summary>
  /// Handle mouse.
  /// </summary>
  /// <param name="mouse">The mouse value.</param>
  public virtual void HandleMouse(MouseEvent mouse) { }
  /// <summary>
  /// Gets the request render.
  /// </summary>
  public void RequestRender() => Renderer?.RequestRender();

  /// <summary>
  /// Destroy.
  /// </summary>
  public virtual void Destroy()
  {
    Emit("destroyed");
    foreach (var child in GetChildren()) child.Destroy();
    RemoveAllListeners();
  }

  /// <summary>
  /// Render.
  /// </summary>
  /// <param name="buffer">The buffer value.</param>
  /// <param name="deltaTime">The deltaTime value.</param>
  public virtual void Render(RenderBuffer buffer, double deltaTime)
  {
    if (!Visible || Opacity == 0) return;

    ScreenX = (Parent?.ScreenX ?? 0) + X;
    ScreenY = (Parent?.ScreenY ?? 0) + Y;

    float previous = buffer.Opacity;
    try
    {
      buffer.Opacity *= Opacity;
      RenderSelf(buffer, deltaTime);
      RenderContents(buffer, deltaTime);
    }
    finally
    {
      buffer.Opacity = previous;
    }
  }

  internal virtual void RenderContents(RenderBuffer buffer, double deltaTime)
  {
    // Stable ordering, rebuilt only after mutation. No callback runs under the list lock.
    var ordered = _renderOrder;
    if (ordered is null)
    {
      lock (_children)
        ordered = _renderOrder ??= _children.OrderBy(child => child.ZIndex).ToArray();
    }
    foreach (var child in ordered)
    {
      if (!child.Visible) continue;
      try
      {
        child.Render(buffer, deltaTime);
      }
      catch (Exception error)
      {
        error.Data["TermBlade.Renderable"] ??= child.Id;
        throw;
      }
    }
  }

  /// <summary>Writes this node into the current clip. The parent traversal paints children afterward.</summary>
  protected abstract void RenderSelf(RenderBuffer buffer, double deltaTime);
}
