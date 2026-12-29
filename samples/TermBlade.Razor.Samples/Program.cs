using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TermBlade.Razor.Hosting;
using TermBlade.Razor.Samples.Components;

Console.OutputEncoding = Encoding.UTF8;

var sample = args.Length > 0 ? args[0].ToLowerInvariant() : "layout";

var builder = Host.CreateDefaultBuilder(args);
if (sample is "github" or "openapi")
{
  try
  {
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
    var data = await ExplorerData.LoadAsync(sample, args.ElementAtOrDefault(1), timeout.Token);
    builder.ConfigureServices(services => services.AddSingleton(data));
  }
  catch (Exception error) when (error is IOException or InvalidDataException or System.Text.Json.JsonException
      or System.ComponentModel.Win32Exception or InvalidOperationException or UnauthorizedAccessException or KeyNotFoundException or OperationCanceledException)
  {
    await Console.Error.WriteLineAsync($"{sample}: {error.Message}");
    Environment.ExitCode = 2;
    return;
  }
}

var hostBuilder = sample switch
{
  "openapi" or "github" => builder.UseTermBladeRazor<ExplorerSample>(),
  "layout" => builder.UseTermBladeRazor<LayoutSample>(),
  "styled" => builder.UseTermBladeRazor<StyledSample>(),
  "editor" => builder.UseTermBladeRazor<EditorSample>(),
  "scroll" => builder.UseTermBladeRazor<ScrollSample>(),
  "input" => builder.UseTermBladeRazor<InputSample>(),
  "keypress" => builder.UseTermBladeRazor<KeypressSample>(),
  "ascii" => builder.UseTermBladeRazor<AsciiSample>(),
  "framebuffer" => builder.UseTermBladeRazor<FrameBufferSample>(),
  "code" => builder.UseTermBladeRazor<CodeSample>(),
  "markdown" => builder.UseTermBladeRazor<MarkdownSample>(),
  "diff" => builder.UseTermBladeRazor<DiffSample>(),
  "select" => builder.UseTermBladeRazor<SelectSample>(),
  "slider" => builder.UseTermBladeRazor<SliderSample>(),
  "tabs" => builder.UseTermBladeRazor<TabsSample>(),
  "console" => builder.UseTermBladeRazor<ConsoleSample>(),
  "treeview" => builder.UseTermBladeRazor<TreeViewSample>(),
  "calendar" => builder.UseTermBladeRazor<CalendarSample>(),
  "chess" => builder.UseTermBladeRazor<ChessSample>(),
  "todo" => builder.UseTermBladeRazor<TodoSample>(),
  "tutorial" => builder.UseTermBladeRazor<TutorialDashboardSample>(),
  _ => throw new InvalidOperationException($"Unknown sample: '{sample}'. Available samples: layout, styled, editor, scroll, input, keypress, ascii, framebuffer, code, markdown, diff, select, slider, tabs, console, treeview, calendar, chess, tutorial, todo, openapi, github")
};

var host = hostBuilder.Build();
await host.RunAsync();
