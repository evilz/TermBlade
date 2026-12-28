using TermBlade.Core.Events;
using TermBlade.Core.Input;
using TermBlade.Core.Layout;
using TermBlade.Core.Rendering;

namespace TermBlade.Core.Renderables;

/// <summary>
/// Owns a layout node, participates in focus and paints into a shared cell buffer.
/// </summary>
public abstract class Renderable : EventEmitter
{
  private static int _idSeq;

  /// <summary>
  /// Identifier used to distinguish this instance from its peers.
  /// </summary>
  public string Id { get; set; }
  /// <summary>
  /// Sizing constraints and computed geometry used when rendering this element.
  /// </summary>
  public FlexNode LayoutNode { get; } = new();

  /// <summary>
  /// Selects the main axis and the order in which children are placed.
  /// </summary>
  public virtual FlexDirection FlexDirection { get => LayoutNode.FlexDirection; set => LayoutNode.FlexDirection = value; }
  /// <summary>
  /// Positions children across the axis perpendicular to the flow.
  /// </summary>
  public virtual AlignItems AlignItems { get => LayoutNode.AlignItems; set => LayoutNode.AlignItems = value; }
  /// <summary>
  /// Distributes unused space along the main axis.
  /// </summary>
  public virtual JustifyContent JustifyContent { get => LayoutNode.JustifyContent; set => LayoutNode.JustifyContent = value; }
  /// <summary>
  /// Relative share of positive free space. Zero disables growth.
  /// </summary>
  public virtual float FlexGrow { get => LayoutNode.FlexGrow; set => LayoutNode.FlexGrow = value; }
  /// <summary>
  /// Relative share of a space deficit. Zero prevents shrinking.
  /// </summary>
  public virtual float FlexShrink { get => LayoutNode.FlexShrink; set => LayoutNode.FlexShrink = value; }
  /// <summary>
  /// Determines whether this node participates in normal flow or uses absolute offsets.
  /// </summary>
  public virtual string Position { get => LayoutNode.Position; set => LayoutNode.Position = value; }
  /// <summary>
  /// Offset from the top edge when positioning an absolute child.
  /// </summary>
  public virtual int? Top { get => LayoutNode.Top; set => LayoutNode.Top = value; }
  /// <summary>
  /// Offset from the left edge when positioning an absolute child.
  /// </summary>
  public virtual int? Left { get => LayoutNode.Left; set => LayoutNode.Left = value; }
  /// <summary>
  /// Offset from the right edge when positioning an absolute child.
  /// </summary>
  public virtual int? Right { get => LayoutNode.Right; set => LayoutNode.Right = value; }
  /// <summary>
  /// Offset from the bottom edge when positioning an absolute child.
  /// </summary>
  public virtual int? Bottom { get => LayoutNode.Bottom; set => LayoutNode.Bottom = value; }
  /// <summary>
  /// Cells reserved inside the top edge before placing children.
  /// </summary>
  public virtual int PaddingTop { get => LayoutNode.PaddingTop; set => LayoutNode.PaddingTop = value; }
  /// <summary>
  /// Cells reserved inside the right edge before placing children.
  /// </summary>
  public virtual int PaddingRight { get => LayoutNode.PaddingRight; set => LayoutNode.PaddingRight = value; }
  /// <summary>
  /// Cells reserved inside the bottom edge before placing children.
  /// </summary>
  public virtual int PaddingBottom { get => LayoutNode.PaddingBottom; set => LayoutNode.PaddingBottom = value; }
  /// <summary>
  /// Cells reserved inside the left edge before placing children.
  /// </summary>
  public virtual int PaddingLeft { get => LayoutNode.PaddingLeft; set => LayoutNode.PaddingLeft = value; }
  /// <summary>
  /// Space outside the top edge in terminal cells.
  /// </summary>
  public virtual int MarginTop { get => LayoutNode.MarginTop; set => LayoutNode.MarginTop = value; }
  /// <summary>
  /// Space outside the right edge in terminal cells.
  /// </summary>
  public virtual int MarginRight { get => LayoutNode.MarginRight; set => LayoutNode.MarginRight = value; }
  /// <summary>
  /// Space outside the bottom edge in terminal cells.
  /// </summary>
  public virtual int MarginBottom { get => LayoutNode.MarginBottom; set => LayoutNode.MarginBottom = value; }
  /// <summary>
  /// Space outside the left edge in terminal cells.
  /// </summary>
  public virtual int MarginLeft { get => LayoutNode.MarginLeft; set => LayoutNode.MarginLeft = value; }

  /// <summary>
  /// Parses a fixed, automatic or percentage width and updates the layout node.
  /// </summary>
  public virtual void SetWidth(object? value) => LayoutNode.Width = LayoutDimension.Parse(value);
  /// <summary>
  /// Parses a fixed, automatic or percentage height and updates the layout node.
  /// </summary>
  public virtual void SetHeight(object? value) => LayoutNode.Height = LayoutDimension.Parse(value);
  /// <summary>Parses the initial width before the first layout pass.</summary>
  protected void SetInitialWidth(object? value) => LayoutNode.Width = LayoutDimension.Parse(value);
  /// <summary>Parses the initial height before the first layout pass.</summary>
  protected void SetInitialHeight(object? value) => LayoutNode.Height = LayoutDimension.Parse(value);

  /// <summary>
  /// Horizontal offset from the parent in cells.
  /// </summary>
  public int X => LayoutNode.ComputedX;
  /// <summary>
  /// Vertical offset from the parent in rows.
  /// </summary>
  public int Y => LayoutNode.ComputedY;
  /// <summary>
  /// Number of columns assigned by the last layout pass.
  /// </summary>
  public int ComputedWidth => LayoutNode.ComputedWidth;
  /// <summary>
  /// Number of rows assigned by the last layout pass.
  /// </summary>
  public int ComputedHeight => LayoutNode.ComputedHeight;

  /// <summary>
  /// Absolute column used for drawing and hit testing.
  /// </summary>
  public int ScreenX { get; internal set; }
  /// <summary>
  /// Absolute row used for drawing and hit testing.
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
  /// Set to false to skip painting this subtree.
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
  /// Indicates whether this control accepts keyboard focus.
  /// </summary>
  public bool Focusable { get; set; } = false;
  /// <summary>
  /// True while this control holds keyboard focus.
  /// </summary>
  public bool Focused { get; private set; } = false;

  /// <summary>
  /// Containing renderable, or null for a detached node or root.
  /// </summary>
  public Renderable? Parent { get; private set; }
  /// <summary>Host that receives focus and frame requests, or null for standalone rendering.</summary>
  protected CliRenderer? Renderer { get; private set; }

  private readonly List<Renderable> _children = new();
  private volatile Renderable[]? _renderOrder = [];
  private volatile bool _destroyed;

  /// <summary>Creates a layout node and assigns an initial identifier.</summary>
  protected Renderable(CliRenderer? renderer = null)
  {
    Id = $"renderable_{Interlocked.Increment(ref _idSeq)}";
    Renderer = renderer;
  }

  /// <summary>
  /// Adds or reparents a child renderable.
  /// </summary>
  /// <param name="child">Child element whose parent relationship changes.</param>
  /// <exception cref="ArgumentNullException">The child is null.</exception>
  /// <exception cref="ArgumentException">Adding the child would create a cycle.</exception>
  /// <exception cref="InvalidOperationException">A detach callback reparented the child elsewhere.</exception>
  /// <exception cref="ObjectDisposedException">This renderable or the child was destroyed.</exception>
  public void Add(Renderable child)
  {
    ArgumentNullException.ThrowIfNull(child);
    ThrowIfDestroyed();
    if (child._destroyed)
      throw new ObjectDisposedException(child.GetType().Name);
    if (ReferenceEquals(child.Parent, this))
      return;

    for (Renderable? ancestor = this; ancestor != null; ancestor = ancestor.Parent)
    {
      if (ReferenceEquals(ancestor, child))
        throw new ArgumentException("Adding this renderable would create a cycle.", nameof(child));
    }

    if (child.Parent is { } previousParent)
      previousParent.Remove(child);
    else if (!ReferenceEquals(child.Renderer, Renderer))
      child.DetachRenderer();

    ThrowIfDestroyed();
    if (child._destroyed)
      throw new ObjectDisposedException(child.GetType().Name);
    if (ReferenceEquals(child.Parent, this))
      return;
    if (child.Parent != null)
      throw new InvalidOperationException("A detach callback reparented the child elsewhere.");

    // Detaching can invoke user callbacks that change the tree. Revalidate the
    // ancestry before attaching so a callback cannot introduce a cycle.
    for (Renderable? ancestor = this; ancestor != null; ancestor = ancestor.Parent)
    {
      if (ReferenceEquals(ancestor, child))
        throw new ArgumentException("Adding this renderable would create a cycle.", nameof(child));
    }

    lock (_children)
    {
      ThrowIfDestroyed();
      child.Parent = this;
      child.SetRenderer(Renderer);
      _children.Add(child);
      _renderOrder = null;
      LayoutNode.AddChild(child.LayoutNode);
    }
  }

  private void ThrowIfDestroyed()
  {
    if (_destroyed)
      throw new ObjectDisposedException(GetType().Name);
  }

  /// <summary>
  /// Detaches a child renderable without destroying it.
  /// </summary>
  /// <param name="id">Identifier used to distinguish this instance.</param>
  public void Remove(string id)
  {
    Renderable? child;
    lock (_children) child = _children.FirstOrDefault(c => c.Id == id);
    if (child != null)
      Remove(child);
  }

  private void Remove(Renderable child)
  {
    lock (_children)
    {
      if (!_children.Remove(child)) return;
      _renderOrder = null;
      LayoutNode.RemoveChild(child.LayoutNode);
      if (ReferenceEquals(child.Parent, this))
        child.Parent = null;
    }
    child.DetachRenderer();
  }

  /// <summary>
  /// Returns a copy of the child list in insertion order.
  /// </summary>
  public List<Renderable> GetChildren()
  {
    lock (_children) return new(_children);
  }

  internal bool CanBeFocusedBy(CliRenderer renderer)
    => !_destroyed && Focused && ReferenceEquals(Renderer, renderer);

  /// <summary>
  /// Requests keyboard focus from the owning renderer. Detached or destroyed controls ignore the request.
  /// </summary>
  public void Focus()
  {
    var renderer = Renderer;
    if (_destroyed || Focused || renderer == null) return;
    Focused = true;

    FocusResult result;
    try
    {
      result = renderer.OnRenderableFocused(this);
    }
    catch
    {
      if (!renderer.IsCurrentFocus(this))
        Focused = false;
      throw;
    }

    if (result == FocusResult.Rejected)
    {
      if (!renderer.IsCurrentFocus(this))
        Focused = false;
      return;
    }

    // A blur callback may have focused this renderable reentrantly while the
    // outer focus transition was waiting for the callback to finish.
    if (result == FocusResult.Acquired)
      Emit("focused");
  }

  /// <summary>
  /// Releases this control's keyboard focus.
  /// </summary>
  public void Blur()
    => Blur(Renderer);

  private void Blur(CliRenderer? renderer)
  {
    if (!Focused) return;
    Focused = false;
    renderer?.OnRenderableBlurred(this);
    Emit("blurred");
  }

  /// <summary>
  /// Processes a decoded keystroke. Handlers can prevent the default action.
  /// </summary>
  /// <param name="key">Decoded key delivered by the input dispatcher.</param>
  public virtual void HandleKey(KeyEvent key) { }
  /// <summary>
  /// Processes pointer activity for this control in terminal coordinates.
  /// </summary>
  /// <param name="mouse">Decoded pointer activity.</param>
  public virtual void HandleMouse(MouseEvent mouse) { }
  /// <summary>
  /// Schedules a frame on the owning renderer if the element is still attached.
  /// </summary>
  public void RequestRender()
  {
    if (!_destroyed)
      Renderer?.RequestRender();
  }

  /// <summary>
  /// Destroys this renderable and its children, detaches it from its parent and renderer,
  /// and releases owned resources. Repeated calls have no effect.
  /// </summary>
  public virtual void Destroy()
  {
    if (_destroyed) return;
    _destroyed = true;

    Exception? failure = null;
    try
    {
      if (Parent is { } parent)
        parent.Remove(this);
      else
        DetachRenderer();
    }
    catch (Exception exception)
    {
      failure = exception;
    }
    try
    {
      Emit("destroyed");
    }
    catch (Exception exception)
    {
      failure ??= exception;
    }

    foreach (var child in GetChildren())
    {
      try
      {
        child.Destroy();
      }
      catch (Exception exception)
      {
        failure ??= exception;
      }
    }

    try
    {
      DisposeResources();
    }
    catch (Exception exception)
    {
      failure ??= exception;
    }
    finally
    {
      RemoveAllListeners();
    }

    if (failure != null)
      System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
  }

  /// <summary>Releases resources owned by this renderable when it is destroyed.</summary>
  protected virtual void DisposeResources() { }

  /// <summary>
  /// Paints visible content into the supplied buffer using the last computed layout.
  /// </summary>
  /// <param name="buffer">Destination for the current frame.</param>
  /// <param name="deltaTime">Seconds elapsed since the previous frame.</param>
  public virtual void Render(RenderBuffer buffer, double deltaTime)
  {
    if (_destroyed || !Visible || Opacity == 0) return;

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

  private bool Contains(Renderable renderable)
  {
    for (Renderable? current = renderable; current != null; current = current.Parent)
    {
      if (ReferenceEquals(current, this))
        return true;
    }

    return false;
  }

  private void DetachRenderer()
  {
    var owner = Renderer;
    var focused = owner?.CurrentFocus;
    var shouldBlur = focused != null && Contains(focused);
    SetRenderer(null);
    if (shouldBlur)
      focused!.Blur(owner);
  }

  private void SetRenderer(CliRenderer? renderer)
  {
    Renderer = renderer;
    foreach (var child in GetChildren())
      child.SetRenderer(renderer);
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
