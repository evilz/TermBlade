namespace TermBlade.Docs.Wasm.Terminal.Commands;

internal sealed class RunCommand(Func<string, Task> launch) : ITerminalCommand
{
  public string Name => "run";
  public string Description => "Launch todo, dashboard or a gallery component. Ctrl+C exits.";

  public Task ExecuteAsync(string[] args, ITerminalOutput output) =>
      args.Length == 1 ? launch(args[0]) : output.WriteLineAsync("Usage: run todo | run dashboard | run <component>");
}
