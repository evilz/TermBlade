using TermBlade.Core.Ansi;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Renders a calendar picker.
/// </summary>
public sealed class CalendarPicker : RenderableComponentBase<CalendarPickerRenderable>
{
  /// <summary>Month to display in the calendar.</summary>
  [Parameter] public DateOnly DisplayMonth { get; set; } = DateOnly.FromDateTime(DateTime.Today);
  /// <summary>Date to highlight in the displayed month.</summary>
  [Parameter] public DateOnly? HighlightedDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

  /// <inheritdoc />
  protected override CalendarPickerRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(CalendarPickerRenderable renderable)
  {
    renderable.DisplayMonth = DisplayMonth;
    renderable.HighlightedDate = HighlightedDate;
  }
}
