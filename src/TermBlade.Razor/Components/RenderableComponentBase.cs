using Microsoft.AspNetCore.Components;
using TermBlade.Core.Layout;
using TermBlade.Core.Renderables;
using TermBlade.Razor.Hosting;

namespace TermBlade.Razor.Components;

/// <summary>
/// Creates a renderable on mount, applies parameter changes and detaches it on disposal.
/// </summary>
public abstract class RenderableComponentBase<TRenderable> : ComponentBase, IDisposable where TRenderable : Renderable
{
  private bool _initialized;
  private CommonParameterState _initialState;

  /// <summary>Application context injected by the terminal host.</summary>
  [Inject] protected TermBladeAppContext App { get; set; } = null!;
  /// <summary>Nearest enclosing Razor container, or null at the root.</summary>
  [CascadingParameter] protected IRenderableParent? Parent { get; set; }

  /// <summary>Unique identifier.</summary>
  [Parameter] public string? Id { get; set; }
  /// <summary>Width in terminal columns or a percentage of the parent width.</summary>
  [Parameter] public string? Width { get; set; }
  /// <summary>Height in rows or a percentage of the parent height.</summary>
  [Parameter] public string? Height { get; set; }
  /// <summary>Flex layout direction.</summary>
  [Parameter] public FlexDirection? FlexDirection { get; set; }
  /// <summary>Cross-axis alignment.</summary>
  [Parameter] public AlignItems? AlignItems { get; set; }
  /// <summary>Main-axis alignment.</summary>
  [Parameter] public JustifyContent? JustifyContent { get; set; }
  /// <summary>Relative share of extra space on the main axis.</summary>
  [Parameter] public float? FlexGrow { get; set; }
  /// <summary>Relative share of the space deficit on the main axis.</summary>
  [Parameter] public float? FlexShrink { get; set; }
  /// <summary>Use absolute to position the component outside the flex flow.</summary>
  [Parameter] public string? LayoutPosition { get; set; }
  /// <summary>Offset from the top edge for absolute positioning.</summary>
  [Parameter] public int? Top { get; set; }
  /// <summary>Offset from the left edge for absolute positioning.</summary>
  [Parameter] public int? Left { get; set; }
  /// <summary>Offset from the right edge for absolute positioning.</summary>
  [Parameter] public int? Right { get; set; }
  /// <summary>Offset from the bottom edge for absolute positioning.</summary>
  [Parameter] public int? Bottom { get; set; }
  /// <summary>Inner spacing at the top edge in rows.</summary>
  [Parameter] public int? PaddingTop { get; set; }
  /// <summary>Inner spacing at the right edge in columns.</summary>
  [Parameter] public int? PaddingRight { get; set; }
  /// <summary>Inner spacing at the bottom edge in rows.</summary>
  [Parameter] public int? PaddingBottom { get; set; }
  /// <summary>Inner spacing at the left edge in columns.</summary>
  [Parameter] public int? PaddingLeft { get; set; }
  /// <summary>Outer spacing at the top edge in rows.</summary>
  [Parameter] public int? MarginTop { get; set; }
  /// <summary>Outer spacing at the right edge in columns.</summary>
  [Parameter] public int? MarginRight { get; set; }
  /// <summary>Outer spacing at the bottom edge in rows.</summary>
  [Parameter] public int? MarginBottom { get; set; }
  /// <summary>Outer spacing at the left edge in columns.</summary>
  [Parameter] public int? MarginLeft { get; set; }
  /// <summary>Higher values draw later. Equal values preserve sibling order.</summary>
  [Parameter] public int? ZIndex { get; set; }
  /// <summary>False skips drawing this subtree without removing its layout node.</summary>
  [Parameter] public bool? Visible { get; set; }
  /// <summary>Multiplier for draws in the component subtree, from zero (invisible) to one (unchanged).</summary>
  [Parameter] public float? Opacity { get; set; }
  /// <summary>Whether the component can receive focus.</summary>
  [Parameter] public bool? Focusable { get; set; }
  /// <summary>Whether to auto-focus on mount.</summary>
  [Parameter] public bool AutoFocus { get; set; }

  /// <summary>
  /// Underlying terminal element created when this component mounts.
  /// </summary>
  public TRenderable Renderable { get; private set; } = null!;

  /// <inheritdoc />
  protected override void OnInitialized()
  {
    Renderable = CreateRenderable(App.Renderer);
    _initialState = CommonParameterState.Capture(Renderable);
    OnRenderableCreated(Renderable);

    if (Parent != null)
      Parent.AddChild(Renderable);
    else
      App.Renderer.Root.Add(Renderable);

    ApplyCommonParameters(Renderable);
    ApplyParameters(Renderable);
    _initialized = true;
    App.RequestRender();
  }

  /// <inheritdoc />
  protected override void OnParametersSet()
  {
    if (!_initialized)
      return;

    ApplyCommonParameters(Renderable);
    ApplyParameters(Renderable);
    App.RequestRender();
  }

  /// <inheritdoc />
  protected override void OnAfterRender(bool firstRender)
  {
    if (firstRender && AutoFocus)
    {
      Renderable.Focus();
      App.RequestRender();
    }
  }

  /// <summary>Connects event handlers once before attaching the new renderable.</summary>
  protected virtual void OnRenderableCreated(TRenderable renderable)
  {
  }

  /// <summary>Creates the backing renderable for the current host.</summary>
  protected abstract TRenderable CreateRenderable(TermBlade.Core.Rendering.CliRenderer renderer);

  /// <summary>Copies component-specific parameters to the mounted renderable.</summary>
  protected abstract void ApplyParameters(TRenderable renderable);

  /// <summary>Signals the terminal loop to draw another frame.</summary>
  protected void InvokeRender() => App.RequestRender();

  /// <summary>Runs the callback on the Razor dispatcher and routes failures through Blazor.</summary>
  protected void DispatchEvent(Func<Task> callback)
  {
    _ = InvokeAsync(async () =>
    {
      try
      {
        await callback().ConfigureAwait(false);
      }
      catch (Exception ex)
      {
        await DispatchExceptionAsync(ex).ConfigureAwait(false);
      }
    });
  }

  private void ApplyCommonParameters(TRenderable renderable)
  {
    _initialState.Apply(renderable);

    renderable.Id = Id ?? _initialState.Id;
    renderable.SetWidth(Width);
    renderable.SetHeight(Height);
    renderable.FlexDirection = FlexDirection ?? _initialState.FlexDirection;
    renderable.AlignItems = AlignItems ?? _initialState.AlignItems;
    renderable.JustifyContent = JustifyContent ?? _initialState.JustifyContent;
    renderable.FlexGrow = FlexGrow ?? _initialState.FlexGrow;
    renderable.FlexShrink = FlexShrink ?? _initialState.FlexShrink;
    renderable.Position = LayoutPosition ?? _initialState.Position;
    renderable.Top = Top ?? _initialState.Top;
    renderable.Left = Left ?? _initialState.Left;
    renderable.Right = Right ?? _initialState.Right;
    renderable.Bottom = Bottom ?? _initialState.Bottom;
    renderable.PaddingTop = PaddingTop ?? _initialState.PaddingTop;
    renderable.PaddingRight = PaddingRight ?? _initialState.PaddingRight;
    renderable.PaddingBottom = PaddingBottom ?? _initialState.PaddingBottom;
    renderable.PaddingLeft = PaddingLeft ?? _initialState.PaddingLeft;
    renderable.MarginTop = MarginTop ?? _initialState.MarginTop;
    renderable.MarginRight = MarginRight ?? _initialState.MarginRight;
    renderable.MarginBottom = MarginBottom ?? _initialState.MarginBottom;
    renderable.MarginLeft = MarginLeft ?? _initialState.MarginLeft;
    renderable.ZIndex = ZIndex ?? _initialState.ZIndex;
    renderable.Visible = Visible ?? _initialState.Visible;
    renderable.Opacity = Opacity ?? _initialState.Opacity;
    renderable.Focusable = Focusable ?? _initialState.Focusable;
  }

  /// <summary>Releases owned resources when disposing is true. Repeated calls have no effect.</summary>
  protected virtual void Dispose(bool disposing)
  {
    if (!disposing || !_initialized)
      return;

    if (Parent != null)
      Parent.RemoveChild(Renderable);
    else
      App.Renderer.Root.Remove(Renderable.Id);

    Renderable.Destroy();
    App.RequestRender();
    _initialized = false;
  }

  /// <summary>
  /// Releases this instance's resources. Repeated calls are safe.
  /// </summary>
  public void Dispose()
  {
    Dispose(true);
    GC.SuppressFinalize(this);
  }

  private readonly record struct CommonParameterState(
      string Id,
      FlexDirection FlexDirection,
      AlignItems AlignItems,
      JustifyContent JustifyContent,
      float FlexGrow,
      float FlexShrink,
      string Position,
      int? Top,
      int? Left,
      int? Right,
      int? Bottom,
      int PaddingTop,
      int PaddingRight,
      int PaddingBottom,
      int PaddingLeft,
      int MarginTop,
      int MarginRight,
      int MarginBottom,
      int MarginLeft,
      int ZIndex,
      bool Visible,
      float Opacity,
      bool Focusable)
  {
    /// <summary>
    /// Saves the initial layout so omitted parameters can revert to their defaults.
    /// </summary>
    /// <param name="renderable">Terminal element associated with the Razor component.</param>
    public static CommonParameterState Capture(Renderable renderable)
        => new(
            renderable.Id,
            renderable.FlexDirection,
            renderable.AlignItems,
            renderable.JustifyContent,
            renderable.FlexGrow,
            renderable.FlexShrink,
            renderable.Position,
            renderable.Top,
            renderable.Left,
            renderable.Right,
            renderable.Bottom,
            renderable.PaddingTop,
            renderable.PaddingRight,
            renderable.PaddingBottom,
            renderable.PaddingLeft,
            renderable.MarginTop,
            renderable.MarginRight,
            renderable.MarginBottom,
            renderable.MarginLeft,
            renderable.ZIndex,
            renderable.Visible,
            renderable.Opacity,
            renderable.Focusable);

    /// <summary>
    /// Restores the saved layout before applying the next parameter set.
    /// </summary>
    /// <param name="renderable">Terminal element associated with the Razor component.</param>
    public void Apply(Renderable renderable)
    {
      renderable.FlexDirection = FlexDirection;
      renderable.AlignItems = AlignItems;
      renderable.JustifyContent = JustifyContent;
      renderable.FlexGrow = FlexGrow;
      renderable.FlexShrink = FlexShrink;
      renderable.Position = Position;
      renderable.Top = Top;
      renderable.Left = Left;
      renderable.Right = Right;
      renderable.Bottom = Bottom;
      renderable.PaddingTop = PaddingTop;
      renderable.PaddingRight = PaddingRight;
      renderable.PaddingBottom = PaddingBottom;
      renderable.PaddingLeft = PaddingLeft;
      renderable.MarginTop = MarginTop;
      renderable.MarginRight = MarginRight;
      renderable.MarginBottom = MarginBottom;
      renderable.MarginLeft = MarginLeft;
      renderable.ZIndex = ZIndex;
      renderable.Visible = Visible;
      renderable.Opacity = Opacity;
      renderable.Focusable = Focusable;
    }
  }
}
