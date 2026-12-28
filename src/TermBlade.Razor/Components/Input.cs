using Microsoft.AspNetCore.Components;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Edits a single line of text with a movable cursor.
/// </summary>
public sealed class Input : RenderableComponentBase<InputRenderable>
{
  /// <summary>Current text value of the input.</summary>
  [Parameter] public string? Value { get; set; }
  /// <summary>Callback when value changes (two-way binding).</summary>
  [Parameter] public EventCallback<string> ValueChanged { get; set; }
  /// <summary>Receives the text after an editing action.</summary>
  [Parameter] public EventCallback<string> OnInput { get; set; }
  /// <summary>Receives the current text on blur or Enter.</summary>
  [Parameter] public EventCallback<string> OnChange { get; set; }
  /// <summary>Callback when Enter key is pressed.</summary>
  [Parameter] public EventCallback<string> OnEnter { get; set; }
  /// <summary>Placeholder text shown when empty.</summary>
  [Parameter] public string? Placeholder { get; set; }
  /// <summary>Color of placeholder text.</summary>
  [Parameter] public string? PlaceholderColor { get; set; }
  /// <summary>Color of the text cursor.</summary>
  [Parameter] public string? CursorColor { get; set; }
  /// <summary>Text foreground color.</summary>
  [Parameter] public string? Fg { get; set; }
  /// <summary>Text background color.</summary>
  [Parameter] public string? Bg { get; set; }
  /// <summary>Maximum UTF-16 length. Truncation preserves grapheme boundaries.</summary>
  [Parameter] public int? MaxLength { get; set; }

  /// <inheritdoc />
  protected override InputRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void OnRenderableCreated(InputRenderable renderable)
  {
    renderable.On("input", data =>
    {
      var value = data?.ToString() ?? string.Empty;
      DispatchEvent(async () =>
      {
        if (ValueChanged.HasDelegate)
          await ValueChanged.InvokeAsync(value).ConfigureAwait(false);
        if (OnInput.HasDelegate)
          await OnInput.InvokeAsync(value).ConfigureAwait(false);
      });
    });

    renderable.On("change", data =>
    {
      var value = data?.ToString() ?? string.Empty;
      DispatchEvent(async () =>
      {
        if (ValueChanged.HasDelegate)
          await ValueChanged.InvokeAsync(value).ConfigureAwait(false);
        if (OnChange.HasDelegate)
          await OnChange.InvokeAsync(value).ConfigureAwait(false);
      });
    });

    renderable.On("enter", data =>
    {
      var value = data?.ToString() ?? string.Empty;
      DispatchEvent(async () =>
      {
        if (OnEnter.HasDelegate)
          await OnEnter.InvokeAsync(value).ConfigureAwait(false);
      });
    });
  }

  /// <inheritdoc />
  protected override void ApplyParameters(InputRenderable renderable)
  {
    var value = Value ?? string.Empty;
    if (renderable.Value != value)
      renderable.Value = value;
    renderable.Placeholder = Placeholder;
    renderable.PlaceholderColor = PlaceholderColor;
    renderable.CursorColor = CursorColor;
    renderable.Fg = Fg;
    renderable.Bg = Bg;
    renderable.MaxLength = MaxLength;
  }
}
