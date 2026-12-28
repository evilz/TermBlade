using TermBlade.Docs.Wasm.Terminal.Previews;

namespace TermBlade.Docs.Wasm.Terminal.Commands;

public sealed class ComponentsCommand : ITerminalCommand
{
  public string Name => "components";
  public string Description => "List available gallery demos";

  public async Task ExecuteAsync(string[] args, ITerminalOutput output)
  {
    await output.WriteLineAsync(string.Join(", ", ComponentPreviewService.Names));
    await output.WriteLineAsync("Use 'demo <component>' to render its first frame.");
  }
}
