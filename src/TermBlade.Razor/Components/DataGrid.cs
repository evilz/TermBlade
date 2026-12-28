using TermBlade.Core.Ansi;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Renders tabular data as a data grid.
/// </summary>
public sealed class DataGrid : RenderableComponentBase<DataGridRenderable>
{
  /// <summary>Column headings in display order.</summary>
  [Parameter] public IReadOnlyList<string> Columns { get; set; } = [];
  /// <summary>Cell values grouped by row.</summary>
  [Parameter] public IReadOnlyList<IReadOnlyList<string>> Rows { get; set; } = [];

  /// <inheritdoc />
  protected override DataGridRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(DataGridRenderable renderable)
  {
    renderable.Columns = Columns;
    renderable.Rows = Rows;
  }
}
