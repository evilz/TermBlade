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

  [Fact]
  public async Task RunHandsTheTerminalToTheApplicationUntilExit()
  {
    var shell = new FakeShell { Prompt = "> " };
    var output = new Output();
    shell.SetOutput(output);
    shell.RegisterCommand(new RunCommand(name =>
    {
      shell.InApplication = name == "todo";
      return Task.CompletedTask;
    }));
    await shell.ProcessInputAsync("run\r");
    Assert.Contains("Usage: run todo", output.Text.ToString());
    Assert.EndsWith("> ", output.Text.ToString());
    await shell.ProcessInputAsync("run todo\r");
    Assert.True(shell.InApplication);
    Assert.EndsWith("run todo\n", output.Text.ToString());
  }

  [Fact]
  public async Task BrowserDashboardHandlesArrowsResizeAndDisposal()
  {
    Assert.Null(await BrowserApplication.OpenAsync("unknown", 64, 18));
    await using var app = await BrowserApplication.OpenAsync("DASHBOARD", 64, 18);
    Assert.NotNull(app);
    Assert.Contains("Selected: Build", await Screen(app, 64));
    Assert.Empty(await app.FrameAsync(64, 18));
    Assert.Contains("Selected: Test", await Screen(app, 65, "\u001b[B"));
    Assert.Contains("Selected: Test", await Screen(app, 42));
    await app.DisposeAsync();
    await Assert.ThrowsAsync<ObjectDisposedException>(() => app.FrameAsync(64, 18));
  }

  [Fact]
  public async Task BrowserTodoPreservesSelectionAcrossChangesAndHandlesEmptyViews()
  {
    await using var app = await BrowserApplication.OpenAsync("todo", 64, 18);
    Assert.NotNull(app);
    Assert.Contains("1/4 complete", await Screen(app, 64));
    Assert.Contains("Add > Café", await Screen(app, 65, "aCafé!\u007f"));
    Assert.Contains("Café", await Screen(app, 66, "\r"));
    Assert.Contains("2/5 complete", await Screen(app, 67, "p "));
    Assert.Contains("Edit > Café", await Screen(app, 68, "e"));
    Assert.Contains("Café!", await Screen(app, 69, "!\r"));
    Assert.DoesNotContain("Café", await Screen(app, 70, "x"));
    Assert.Contains("Café!", await Screen(app, 71, "u"));
    Assert.DoesNotContain("Café", await Screen(app, 72, "f"));
    Assert.Contains("Café!", await Screen(app, 73, "f"));
    Assert.Contains("No matches", await Screen(app, 74, "/missing\r"));
    Assert.Contains("5 matches", await Screen(app, 75, "xpec"));
    await app.FrameAsync(75, 18, "aIgnored");
    Assert.DoesNotContain("Ignored", await Screen(app, 76, "\u001b"));
  }

  private static async Task<string> Screen(BrowserApplication app, int width, string input = "")
  {
    // Changing the width forces a full frame, including cells omitted by an ANSI diff.
    var frame = await app.FrameAsync(width, 18, input);
    return System.Text.RegularExpressions.Regex.Replace(frame, @"\x1b\[[0-9;?]*[a-zA-Z]", "",
        System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromSeconds(1));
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
