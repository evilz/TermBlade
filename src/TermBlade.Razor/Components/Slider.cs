using Microsoft.AspNetCore.Components;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;

namespace TermBlade.Razor.Components;

/// <summary>
/// Represents slider.
/// </summary>
public sealed class Slider : RenderableComponentBase<SliderRenderable>
{
  /// <summary>Minimum value.</summary>
  [Parameter] public float Min { get; set; } = 0;
  /// <summary>Maximum value.</summary>
  [Parameter] public float Max { get; set; } = 100;
  /// <summary>Current value.</summary>
  [Parameter] public float Value { get; set; } = 50;
  /// <summary>Callback when value changes (two-way binding).</summary>
  [Parameter] public EventCallback<float> ValueChanged { get; set; }
  /// <summary>Callback when value changes.</summary>
  [Parameter] public EventCallback<float> OnValueChanged { get; set; }
  /// <summary>Step increment for value changes.</summary>
  [Parameter] public float Step { get; set; } = 1;
  /// <summary>Slider orientation: horizontal or vertical.</summary>
  [Parameter] public string Orientation { get; set; } = "horizontal";
  /// <summary>Color of the slider track.</summary>
  [Parameter] public string? TrackColor { get; set; }
  /// <summary>Color of the slider thumb.</summary>
  [Parameter] public string? ThumbColor { get; set; }
  /// <summary>Color of the value display.</summary>
  [Parameter] public string? ValueColor { get; set; }

  /// <inheritdoc />
  protected override SliderRenderable CreateRenderable(CliRenderer renderer) => new(renderer);

  /// <inheritdoc />
  protected override void OnRenderableCreated(SliderRenderable renderable)
  {
    renderable.On("valueChanged", data =>
    {
      var value = data is float single ? single : Convert.ToSingle(data ?? 0f);
      DispatchEvent(async () =>
      {
        if (ValueChanged.HasDelegate)
          await ValueChanged.InvokeAsync(value).ConfigureAwait(false);
        if (OnValueChanged.HasDelegate)
          await OnValueChanged.InvokeAsync(value).ConfigureAwait(false);
      });
    });
  }

  /// <inheritdoc />
  protected override void ApplyParameters(SliderRenderable renderable)
  {
    renderable.Min = Min;
    renderable.Max = Max;
    renderable.Value = Value;
    renderable.Step = Step;
    renderable.Orientation = Orientation;
    renderable.TrackColor = TrackColor;
    renderable.ThumbColor = ThumbColor;
    renderable.ValueColor = ValueColor;
  }
}
