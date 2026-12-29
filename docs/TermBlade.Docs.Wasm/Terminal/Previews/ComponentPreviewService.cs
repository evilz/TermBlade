using System.Text;
using Microsoft.Extensions.DependencyInjection;
using TermBlade.Core.Ansi;
using TermBlade.Core.Layout;
using TermBlade.Core.Rendering;
using TermBlade.Docs.Wasm.Terminal.Previews.Demos;
using TermBlade.Razor.Hosting;

namespace TermBlade.Docs.Wasm.Terminal.Previews;

/// <summary>Mounts a gallery demo in an isolated Razor host and captures its first terminal frame.</summary>
public static class ComponentPreviewService
{
  private const int Width = 54;
  private const int Height = 18;

  // Closed generic calls keep the Razor components available after WebAssembly trimming.
  private static readonly Dictionary<string, Func<NoopComponentRenderer, Task>> Demos =
      new(StringComparer.OrdinalIgnoreCase)
      {
        ["Align"] = renderer => renderer.MountComponentAsync<AlignDemo>(),
        ["AsciiFont"] = renderer => renderer.MountComponentAsync<AsciiFontDemo>(),
        ["AutoComplete"] = renderer => renderer.MountComponentAsync<AutoCompleteDemo>(),
        ["BarChart"] = renderer => renderer.MountComponentAsync<BarChartDemo>(),
        ["Box"] = renderer => renderer.MountComponentAsync<BoxDemo>(),
        ["BreakdownChart"] = renderer => renderer.MountComponentAsync<BreakdownChartDemo>(),
        ["Button"] = renderer => renderer.MountComponentAsync<ButtonDemo>(),
        ["Calendar"] = renderer => renderer.MountComponentAsync<CalendarDemo>(),
        ["CalendarPicker"] = renderer => renderer.MountComponentAsync<CalendarPickerDemo>(),
        ["CalendarPiker"] = renderer => renderer.MountComponentAsync<CalendarPikerDemo>(),
        ["CandlestickChart"] = renderer => renderer.MountComponentAsync<CandlestickChartDemo>(),
        ["Canvas"] = renderer => renderer.MountComponentAsync<CanvasDemo>(),
        ["CanvasImage"] = renderer => renderer.MountComponentAsync<CanvasImageDemo>(),
        ["Carousel"] = renderer => renderer.MountComponentAsync<CarouselDemo>(),
        ["CheckBox"] = renderer => renderer.MountComponentAsync<CheckBoxDemo>(),
        ["Code"] = renderer => renderer.MountComponentAsync<CodeDemo>(),
        ["Columns"] = renderer => renderer.MountComponentAsync<ColumnsDemo>(),
        ["ComboBox"] = renderer => renderer.MountComponentAsync<ComboBoxDemo>(),
        ["Confirm"] = renderer => renderer.MountComponentAsync<ConfirmDemo>(),
        ["ConsoleOverlay"] = renderer => renderer.MountComponentAsync<ConsoleOverlayDemo>(),
        ["DataGrid"] = renderer => renderer.MountComponentAsync<DataGridDemo>(),
        ["Dialog"] = renderer => renderer.MountComponentAsync<DialogDemo>(),
        ["Diff"] = renderer => renderer.MountComponentAsync<DiffDemo>(),
        ["Dislog"] = renderer => renderer.MountComponentAsync<DislogDemo>(),
        ["DoughnutChart"] = renderer => renderer.MountComponentAsync<DoughnutChartDemo>(),
        ["Expander"] = renderer => renderer.MountComponentAsync<ExpanderDemo>(),
        ["FigletText"] = renderer => renderer.MountComponentAsync<FigletTextDemo>(),
        ["Flyout"] = renderer => renderer.MountComponentAsync<FlyoutDemo>(),
        ["FrameBuffer"] = renderer => renderer.MountComponentAsync<FrameBufferDemo>(),
        ["GradientBrush"] = renderer => renderer.MountComponentAsync<GradientBrushDemo>(),
        ["Grid"] = renderer => renderer.MountComponentAsync<GridDemo>(),
        ["HeatMap"] = renderer => renderer.MountComponentAsync<HeatMapDemo>(),
        ["Icon"] = renderer => renderer.MountComponentAsync<IconDemo>(),
        ["Image"] = renderer => renderer.MountComponentAsync<ImageDemo>(),
        ["Input"] = renderer => renderer.MountComponentAsync<InputDemo>(),
        ["JsonText"] = renderer => renderer.MountComponentAsync<JsonTextDemo>(),
        ["Layout"] = renderer => renderer.MountComponentAsync<LayoutDemo>(),
        ["LineChart"] = renderer => renderer.MountComponentAsync<LineChartDemo>(),
        ["LineNumbers"] = renderer => renderer.MountComponentAsync<LineNumbersDemo>(),
        ["LiveDisplay"] = renderer => renderer.MountComponentAsync<LiveDisplayDemo>(),
        ["Markdown"] = renderer => renderer.MountComponentAsync<MarkdownDemo>(),
        ["Markup"] = renderer => renderer.MountComponentAsync<MarkupDemo>(),
        ["MassageBox"] = renderer => renderer.MountComponentAsync<MassageBoxDemo>(),
        ["MessageBox"] = renderer => renderer.MountComponentAsync<MessageBoxDemo>(),
        ["MultiSelect"] = renderer => renderer.MountComponentAsync<MultiSelectDemo>(),
        ["MultiSelectionPrompt"] = renderer => renderer.MountComponentAsync<MultiSelectionPromptDemo>(),
        ["Notification"] = renderer => renderer.MountComponentAsync<NotificationDemo>(),
        ["NumericUpDown"] = renderer => renderer.MountComponentAsync<NumericUpDownDemo>(),
        ["Padder"] = renderer => renderer.MountComponentAsync<PadderDemo>(),
        ["Panel"] = renderer => renderer.MountComponentAsync<PanelDemo>(),
        ["PieChart"] = renderer => renderer.MountComponentAsync<PieChartDemo>(),
        ["ProgressBar"] = renderer => renderer.MountComponentAsync<ProgressBarDemo>(),
        ["ProgressDisplay"] = renderer => renderer.MountComponentAsync<ProgressDisplayDemo>(),
        ["RadioButton"] = renderer => renderer.MountComponentAsync<RadioButtonDemo>(),
        ["RelativePanel"] = renderer => renderer.MountComponentAsync<RelativePanelDemo>(),
        ["Rows"] = renderer => renderer.MountComponentAsync<RowsDemo>(),
        ["Rule"] = renderer => renderer.MountComponentAsync<RuleDemo>(),
        ["ScrollBar"] = renderer => renderer.MountComponentAsync<ScrollBarDemo>(),
        ["ScrollBox"] = renderer => renderer.MountComponentAsync<ScrollBoxDemo>(),
        ["ScrollViewer"] = renderer => renderer.MountComponentAsync<ScrollViewerDemo>(),
        ["SegmentedText"] = renderer => renderer.MountComponentAsync<SegmentedTextDemo>(),
        ["Select"] = renderer => renderer.MountComponentAsync<SelectDemo>(),
        ["SelectionPrompt"] = renderer => renderer.MountComponentAsync<SelectionPromptDemo>(),
        ["Slider"] = renderer => renderer.MountComponentAsync<SliderDemo>(),
        ["Spinner"] = renderer => renderer.MountComponentAsync<SpinnerDemo>(),
        ["SrollViewer"] = renderer => renderer.MountComponentAsync<SrollViewerDemo>(),
        ["StatusDisplay"] = renderer => renderer.MountComponentAsync<StatusDisplayDemo>(),
        ["Tab"] = renderer => renderer.MountComponentAsync<TabDemo>(),
        ["TabSelect"] = renderer => renderer.MountComponentAsync<TabSelectDemo>(),
        ["Table"] = renderer => renderer.MountComponentAsync<TableDemo>(),
        ["Text"] = renderer => renderer.MountComponentAsync<TextDemo>(),
        ["TextPath"] = renderer => renderer.MountComponentAsync<TextPathDemo>(),
        ["TextPrompt"] = renderer => renderer.MountComponentAsync<TextPromptDemo>(),
        ["Textarea"] = renderer => renderer.MountComponentAsync<TextareaDemo>(),
        ["TimeSeriesLineChart"] = renderer => renderer.MountComponentAsync<TimeSeriesLineChartDemo>(),
        ["ToggleSwitch"] = renderer => renderer.MountComponentAsync<ToggleSwitchDemo>(),
        ["Tree"] = renderer => renderer.MountComponentAsync<TreeDemo>(),
        ["TreeView"] = renderer => renderer.MountComponentAsync<TreeViewDemo>(),
      };

  internal static Func<NoopComponentRenderer, Task>? Find(string name) => Demos.GetValueOrDefault(name);

  internal static IEnumerable<string> Names => Demos.Keys;

  /// <summary>Renders a static preview without starting a console reader or render loop.</summary>
  /// <param name="component">Case-insensitive gallery entry name.</param>
  /// <returns>ANSI output for xterm.js or an unknown preview message.</returns>
  /// <exception cref="ArgumentException">The component name is blank.</exception>
  public static async Task<string> RenderPreviewAsync(string component)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(component);
    if (!Demos.TryGetValue(component, out var mount)) return "Unknown preview";

    var services = new ServiceCollection();
    services.AddLogging();
    services.AddTermBladeRazor();
    services.Configure<TermBladeRazorOptions>(options =>
    {
      options.Testing = true;
      options.TestingWidth = Width;
      options.TestingHeight = Height;
    });
    await using var provider = services.BuildServiceProvider();
    var root = provider.GetRequiredService<TermBladeAppContext>().Renderer.Root;
    var renderer = provider.GetRequiredService<NoopComponentRenderer>();
    root.FlexDirection = FlexDirection.Column;
    await mount(renderer);
    return await renderer.Dispatcher.InvokeAsync(() =>
    {
      var buffer = new RenderBuffer(Width, Height);
      buffer.Clear(Rgba.FromCss("#1a1b26"));
      FlexLayout.Calculate(root.LayoutNode, Width, Height);
      root.Render(buffer, 0);
      return ToAnsi(buffer);
    });
  }

  private static string ToAnsi(RenderBuffer buffer)
  {
    var sb = new StringBuilder();
    Rgba? lastFg = null;
    Rgba? lastBg = null;
    TextAttributes? lastAttrs = null;

    sb.Append("\x1b[2J\x1b[H");
    for (var y = 0; y < buffer.Height; y++)
    {
      for (var x = 0; x < buffer.Width; x++)
      {
        var cell = buffer.GetCell(x, y) ?? default;
        if (lastAttrs is null || cell.Attributes != lastAttrs.Value)
        {
          sb.Append("\x1b[0m");
          AnsiCodes.AppendAttributes(sb, cell.Attributes);
          lastFg = null;
          lastBg = null;
          lastAttrs = cell.Attributes;
        }

        if (lastFg is null || cell.Fg != lastFg.Value)
        {
          AnsiCodes.AppendFgColor(sb, cell.Fg);
          lastFg = cell.Fg;
        }

        if (lastBg is null || cell.Bg != lastBg.Value)
        {
          AnsiCodes.AppendBgColor(sb, cell.Bg);
          lastBg = cell.Bg;
        }

        if (cell.Codepoint != 0)
          sb.Append(cell.Grapheme ?? char.ConvertFromUtf32(cell.Codepoint));
      }

      if (y < buffer.Height - 1)
        sb.Append("\r\n");
    }

    sb.Append("\x1b[0m");
    return sb.ToString();
  }
}
