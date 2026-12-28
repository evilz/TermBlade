using Microsoft.AspNetCore.Components;
using TermBlade.Core.Ansi;

namespace TermBlade.Razor.Components;

/// <summary>Shows a window of rows and columns. Change the offsets to scroll without slicing the input data.</summary>
public partial class Table
{
  private TableLayoutResult _layout = new(string.Empty, string.Empty, []);

  /// <summary>Labels in column order. Missing headers leave their cells blank.</summary>
  [Parameter] public IReadOnlyList<string> Headers { get; set; } = [];
  /// <summary>Records in source order. Rows may have different numbers of fields.</summary>
  [Parameter] public IReadOnlyList<IReadOnlyList<string>> Rows { get; set; } = [];
  /// <summary>Number of initial records to skip. Negative offsets start at the first row.</summary>
  [Parameter] public int RowOffset { get; set; }
  /// <summary>Number of leading columns to skip. Negative offsets start at the first column.</summary>
  [Parameter] public int ColumnOffset { get; set; }
  /// <summary>Maximum number of data rows to display. Defaults to 20. Zero hides all data rows.</summary>
  [Parameter] public int VisibleRowCount { get; set; } = 20;
  /// <summary>Maximum width of one field in terminal cells. Defaults to 32 and never falls below MinColumnWidth.</summary>
  [Parameter] public int MaxColumnWidth { get; set; } = 32;
  /// <summary>Minimum width of one field in terminal cells. Defaults to 6 and cannot fall below one.</summary>
  [Parameter] public int MinColumnWidth { get; set; } = 6;
  /// <summary>Column budget for the formatted row including separators. Defaults to 120 cells.</summary>
  [Parameter] public int MaxVisibleWidth { get; set; } = 120;
  /// <summary>Show the header row and its separator above the data.</summary>
  [Parameter] public bool ShowHeaders { get; set; } = true;
  /// <summary>Draw an outer border around the table.</summary>
  [Parameter] public bool ShowBorder { get; set; } = true;
  /// <summary>Include a separator after each visible record.</summary>
  [Parameter] public bool ShowRowSeparators { get; set; }
  /// <summary>Stroke style of the outer box. Defaults to rounded corners.</summary>
  [Parameter] public string BorderStyle { get; set; } = "rounded";
  /// <summary>Color of the outer box and row separators.</summary>
  [Parameter] public string BorderColor { get; set; } = "#38bdf8";
  /// <summary>Foreground color of the header labels.</summary>
  [Parameter] public string HeaderColor { get; set; } = "#facc15";
  /// <summary>Foreground color of data rows.</summary>
  [Parameter] public string TextColor { get; set; } = "#e5e7eb";
  /// <summary>Fill color shared by the box and its rows.</summary>
  [Parameter] public string BackgroundColor { get; set; } = "#020617";
  /// <summary>Terminal style flags for the headers. Defaults to bold.</summary>
  [Parameter] public TextAttributes HeaderAttributes { get; set; } = TextAttributes.Bold;
  /// <summary>Optional text placed in the top border.</summary>
  [Parameter] public string? Title { get; set; }
  /// <summary>Optional text placed in the bottom border.</summary>
  [Parameter] public string? Caption { get; set; }
  /// <summary>Position of the title along the upper edge. Defaults to left.</summary>
  [Parameter] public string TitleAlignment { get; set; } = "left";
  /// <summary>Position of the caption along the lower edge. Defaults to right.</summary>
  [Parameter] public string CaptionAlignment { get; set; } = "right";
  /// <summary>Horizontal size of the outer box. Defaults to the full parent width.</summary>
  [Parameter] public string Width { get; set; } = "100%";
  /// <summary>Vertical size of the outer box. Defaults to the full parent height.</summary>
  [Parameter] public string Height { get; set; } = "100%";
  /// <summary>Relative share of free space along the parent flow axis.</summary>
  [Parameter] public float? FlexGrow { get; set; }
  /// <summary>Number of columns between the left edge and the formatted rows.</summary>
  [Parameter] public int PaddingLeft { get; set; } = 1;
  /// <summary>Number of columns reserved inside the right edge.</summary>
  [Parameter] public int PaddingRight { get; set; } = 1;
  /// <summary>Number of rows reserved above the table content.</summary>
  [Parameter] public int PaddingTop { get; set; } = 1;

  /// <inheritdoc />
  protected override void OnParametersSet()
  {
    _layout = TableLayout.Create(
      Headers,
      Rows,
      RowOffset,
      ColumnOffset,
      VisibleRowCount,
      MinColumnWidth,
      MaxColumnWidth,
      MaxVisibleWidth);
  }
}
