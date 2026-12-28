using Microsoft.AspNetCore.Components;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Displays expandable nodes and tracks the selected item.
/// </summary>
public sealed class TreeView : RenderableComponentBase<TreeViewRenderable>
{
  /// <summary>Top-level tree nodes to render.</summary>
  [Parameter] public List<TreeNode> Nodes { get; set; } = [];
  /// <summary>Typed letters jump to next matching node label.</summary>
  [Parameter] public bool AllowLetterBasedNavigation { get; set; } = true;
  /// <summary>Enables tri-state checkbox rendering and toggling with Space/mouse.</summary>
  [Parameter] public bool CheckboxMode { get; set; } = false;
  /// <summary>Default foreground color for rows.</summary>
  [Parameter] public string? Fg { get; set; }
  /// <summary>Background color for the selected row.</summary>
  [Parameter] public string? SelectedBg { get; set; } = "#0055aa";
  /// <summary>Case-insensitive filter text; matching descendants and ancestor paths stay visible.</summary>
  [Parameter] public string? Filter { get; set; }
  /// <summary>Raised when the selected node changes.</summary>
  [Parameter] public EventCallback<TreeNode> OnSelectionChanged { get; set; }
  /// <summary>Raised when a node expands or collapses.</summary>
  [Parameter] public EventCallback<TreeNode> OnNodeToggled { get; set; }
  /// <summary>Raised when checkbox state changes.</summary>
  [Parameter] public EventCallback<TreeNode> OnNodeChecked { get; set; }
  /// <summary>Raised when Enter activates a leaf node.</summary>
  [Parameter] public EventCallback<TreeNode> OnNodeActivated { get; set; }

  /// <inheritdoc />
  protected override TreeViewRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void OnRenderableCreated(TreeViewRenderable renderable)
  {
    renderable.On("selectionChanged", data =>
    {
      if (data is not TreeNode node) return;
      DispatchEvent(async () =>
      {
        if (OnSelectionChanged.HasDelegate)
          await OnSelectionChanged.InvokeAsync(node).ConfigureAwait(false);
      });
    });

    renderable.On("nodeToggled", data =>
    {
      if (data is not TreeNode node) return;
      DispatchEvent(async () =>
      {
        if (OnNodeToggled.HasDelegate)
          await OnNodeToggled.InvokeAsync(node).ConfigureAwait(false);
      });
    });

    renderable.On("nodeChecked", data =>
    {
      if (data is not TreeNode node) return;
      DispatchEvent(async () =>
      {
        if (OnNodeChecked.HasDelegate)
          await OnNodeChecked.InvokeAsync(node).ConfigureAwait(false);
      });
    });

    renderable.On("nodeActivated", data =>
    {
      if (data is not TreeNode node) return;
      DispatchEvent(async () =>
      {
        if (OnNodeActivated.HasDelegate)
          await OnNodeActivated.InvokeAsync(node).ConfigureAwait(false);
      });
    });
  }

  /// <inheritdoc />
  protected override void ApplyParameters(TreeViewRenderable renderable)
  {
    renderable.Nodes = Nodes;
    renderable.AllowLetterBasedNavigation = AllowLetterBasedNavigation;
    renderable.CheckboxMode = CheckboxMode;
    renderable.Fg = Fg;
    renderable.SelectedBg = SelectedBg;
    renderable.Filter = Filter;
    renderable.Invalidate();
  }
}
