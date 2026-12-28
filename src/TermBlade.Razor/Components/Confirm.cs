using Microsoft.AspNetCore.Components;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Presents two labeled choices and highlights the current answer.
/// </summary>
public sealed class Confirm : RenderableComponentBase<ConfirmRenderable>
{
  /// <summary>The confirmation message to display.</summary>
  [Parameter] public string Message { get; set; } = "Are you sure?";
  /// <summary>Current selection (true = Yes, false = No).</summary>
  [Parameter] public bool Value { get; set; }
  /// <summary>Callback when the value toggles (two-way binding).</summary>
  [Parameter] public EventCallback<bool> ValueChanged { get; set; }
  /// <summary>Callback when the user presses Enter, Y, or N.</summary>
  [Parameter] public EventCallback<bool> OnConfirmed { get; set; }
  /// <summary>Label for the affirmative button.</summary>
  [Parameter] public string YesLabel { get; set; } = "Yes";
  /// <summary>Label for the negative button.</summary>
  [Parameter] public string NoLabel { get; set; } = "No";
  /// <summary>Foreground color.</summary>
  [Parameter] public string? Fg { get; set; }
  /// <summary>Fill color behind the component content.</summary>
  [Parameter] public string? Bg { get; set; }
  /// <summary>Background color of the active button.</summary>
  [Parameter] public string? ActiveBg { get; set; } = "#0055aa";

  /// <inheritdoc />
  protected override ConfirmRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void OnRenderableCreated(ConfirmRenderable renderable)
  {
    renderable.On("valueChanged", data =>
    {
      var value = data is bool b && b;
      DispatchEvent(async () =>
      {
        if (ValueChanged.HasDelegate)
          await ValueChanged.InvokeAsync(value).ConfigureAwait(false);
      });
    });

    renderable.On("confirmed", data =>
    {
      var value = data is bool b && b;
      DispatchEvent(async () =>
      {
        if (OnConfirmed.HasDelegate)
          await OnConfirmed.InvokeAsync(value).ConfigureAwait(false);
      });
    });
  }

  /// <inheritdoc />
  protected override void ApplyParameters(ConfirmRenderable renderable)
  {
    renderable.Message = Message;
    renderable.Value = Value;
    renderable.YesLabel = YesLabel;
    renderable.NoLabel = NoLabel;
    renderable.Fg = Fg;
    renderable.Bg = Bg;
    renderable.ActiveBg = ActiveBg;
  }
}
