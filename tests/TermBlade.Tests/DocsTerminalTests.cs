using System.Text;
using Microsoft.JSInterop;
using TermBlade.Docs.Wasm.Terminal;
using TermBlade.Docs.Wasm.Terminal.Commands;
using TermBlade.Docs.Wasm.Terminal.Interop;

namespace TermBlade.Tests;

public class DocsTerminalTests
{
  [Fact]
  public async Task SplitEscapeSequencesAndPastePreserveCommandOrder()
  {
    var shell = new FakeShell { Prompt = "> " };
    var output = new Output();
    shell.SetOutput(output);
    shell.RegisterCommand(new HelpCommand(shell));
    foreach (var ch in "he\u001b[D\u001b[1;5A\u001bOH\u001b[F\u001b[3~lp\r\nbad\rdiscard\u0003")
      await shell.ProcessInputAsync(ch.ToString());
    var result = output.Text.ToString();
    Assert.StartsWith("help\n", result);
    Assert.Contains("Available Commands", result);
    Assert.Contains("> bad\n", result);
    Assert.Contains("Unknown command: bad", result);
    Assert.EndsWith("> discard^C\n> ", result);
    Assert.DoesNotContain("> \n> ", result);
  }

  [Fact]
  public async Task TerminalDisposesItsModuleEvenWhenJavaScriptFails()
  {
    var js = new Module();
    var terminal = new XtermInterop(js);
    using var reference = DotNetObjectReference.Create(this);
    await terminal.InitAsync("test", reference);
    Assert.Same(reference, js.Reference);
    await Assert.ThrowsAsync<JSException>(() => terminal.DisposeAsync().AsTask());
    await terminal.DisposeAsync();
    Assert.Equal(1, js.Disposals);
  }

  private sealed class Module : IJSRuntime, IJSObjectReference
  {
    public object? Reference { get; private set; }
    public int Disposals { get; private set; }
    public ValueTask<T> InvokeAsync<T>(string identifier, object?[]? args) =>
        InvokeAsync<T>(identifier, default, args);

    public ValueTask<T> InvokeAsync<T>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
      if (identifier == "import") return ValueTask.FromResult((T)(object)this);
      if (identifier == "dispose") throw new JSException("closed");
      if (identifier == "initTerminal") Reference = args![1];
      return default;
    }

    public ValueTask DisposeAsync()
    {
      Disposals++;
      return default;
    }
  }

  private sealed class Output : ITerminalOutput
  {
    public StringBuilder Text { get; } = new();
    public Task WriteAsync(string text) { Text.Append(text); return Task.CompletedTask; }
    public Task WriteLineAsync(string text) => WriteAsync(text + "\n");
    public Task ClearAsync() { Text.Clear(); return Task.CompletedTask; }
  }
}
