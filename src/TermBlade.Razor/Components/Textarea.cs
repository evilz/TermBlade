using Microsoft.AspNetCore.Components;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Edits multiple lines and tracks the cursor as the viewport scrolls.
/// </summary>
public sealed class Textarea : RenderableComponentBase<TextareaRenderable>
{
  /// <summary>Current text content.</summary>
  [Parameter] public string Value { get; set; } = string.Empty;
  /// <summary>Callback when value changes (two-way binding).</summary>
  [Parameter] public EventCallback<string> ValueChanged { get; set; }
  /// <summary>Receives the text after an editing action.</summary>
  [Parameter] public EventCallback<string> OnInput { get; set; }
  /// <summary>Placeholder text when empty.</summary>
  [Parameter] public string? Placeholder { get; set; }
  /// <summary>Use word to wrap at spaces and split long tokens. Use none to scroll the focused line horizontally.</summary>
  [Parameter] public string WrapMode { get; set; } = "word";
  /// <summary>Text foreground color.</summary>
  [Parameter] public string? Fg { get; set; }
  /// <summary>Text background color.</summary>
  [Parameter] public string? Bg { get; set; }
  /// <summary>Whether to display the text cursor.</summary>
  [Parameter] public bool ShowCursor { get; set; } = true;
  /// <summary>Color of the text cursor.</summary>
  [Parameter] public string? CursorColor { get; set; }

  /// <inheritdoc />
  protected override TextareaRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void OnRenderableCreated(TextareaRenderable renderable)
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
  }

  /// <inheritdoc />
  protected override void ApplyParameters(TextareaRenderable renderable)
  {
    renderable.Value = Value;
    renderable.Placeholder = Placeholder;
    renderable.WrapMode = WrapMode;
    renderable.Fg = Fg;
    renderable.Bg = Bg;
    renderable.ShowCursor = ShowCursor;
    renderable.CursorColor = CursorColor;
  }
}
