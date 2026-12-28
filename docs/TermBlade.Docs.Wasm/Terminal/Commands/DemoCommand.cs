using TermBlade.Docs.Wasm.Terminal.Previews;

namespace TermBlade.Docs.Wasm.Terminal.Commands;

public sealed class DemoCommand : ITerminalCommand
{
  public string Name => "demo";
  public string Description => "Render a Razor gallery demo, for example demo Table";

  public async Task ExecuteAsync(string[] args, ITerminalOutput output)
  {
    if (args.Length != 1)
    {
      await output.WriteLineAsync("Usage: demo <component>. Run components for names.");
      return;
    }

    var name = args[0].Equals("chart", StringComparison.OrdinalIgnoreCase) ? "BarChart" : args[0];
    await output.WriteLineAsync(await ComponentPreviewService.RenderPreviewAsync(name));
  }
}
