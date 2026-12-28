using Microsoft.AspNetCore.Components;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// A monthly calendar widget. Displays the days of a given month in a 7-column grid,
/// with optional highlighting of a specific date and alternating row backgrounds.
/// </summary>
public sealed class Calendar : RenderableComponentBase<CalendarRenderable>
{
  /// <summary>Month to render.</summary>
  [Parameter] public DateOnly DisplayMonth { get; set; } = DateOnly.FromDateTime(DateTime.Today);
  /// <summary>Date to highlight using HighlightColor.</summary>
  [Parameter] public DateOnly? HighlightedDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
  /// <summary>Color for month and year title text.</summary>
  [Parameter] public string TitleColor { get; set; } = "#ffffff";
  /// <summary>Title alignment: left, center, or right.</summary>
  [Parameter] public string TitleAlignment { get; set; } = "center";
  /// <summary>Color for day name headers (Su to Sa).</summary>
  [Parameter] public string DayNameColor { get; set; } = "#00c000";
  /// <summary>Color for days in the active month.</summary>
  [Parameter] public string DayColor { get; set; } = "#ffffff";
  /// <summary>Color for leading/trailing days when ShowOtherMonthDays is enabled.</summary>
  [Parameter] public string OtherMonthDayColor { get; set; } = "#555555";
  /// <summary>Color for the highlighted date.</summary>
  [Parameter] public string HighlightColor { get; set; } = "#ff0000";
  /// <summary>Background color for the calendar.</summary>
  [Parameter] public string? BackgroundColor { get; set; }
  /// <summary>Optional background color for alternating week rows.</summary>
  [Parameter] public string? AlternateRowBackgroundColor { get; set; }
  /// <summary>Whether to render adjacent-month days in partial weeks.</summary>
  [Parameter] public bool ShowOtherMonthDays { get; set; } = true;

  /// <inheritdoc />
  protected override CalendarRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void ApplyParameters(CalendarRenderable renderable)
  {
    renderable.DisplayMonth = DisplayMonth;
    renderable.HighlightedDate = HighlightedDate;
    renderable.TitleColor = TitleColor;
    renderable.TitleAlignment = TitleAlignment;
    renderable.DayNameColor = DayNameColor;
    renderable.DayColor = DayColor;
    renderable.OtherMonthDayColor = OtherMonthDayColor;
    renderable.HighlightColor = HighlightColor;
    renderable.BackgroundColor = BackgroundColor;
    renderable.AlternateRowBackgroundColor = AlternateRowBackgroundColor;
    renderable.ShowOtherMonthDays = ShowOtherMonthDays;
  }
}
