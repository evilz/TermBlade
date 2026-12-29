using System.Text;
using Microsoft.Extensions.DependencyInjection;
using TermBlade.Core.Input;
using TermBlade.Core.Layout;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;
using TermBlade.Docs.Wasm.Terminal.Previews;
using TermBlade.Docs.Wasm.Terminal.Previews.Demos;
using TermBlade.Razor.Hosting;

namespace TermBlade.Docs.Wasm.Terminal;

// An isolated component tree per launch. No native console, worker threads or process access.
internal sealed class BrowserApplication : IAsyncDisposable
{
  private readonly ServiceProvider _services;
  private readonly NoopComponentRenderer _components;
  private readonly CliRenderer _terminal;
  private readonly StdinParser _parser = new();
  private readonly StringWriter _output = new();
  private bool _disposed;

  private BrowserApplication(int width, int height)
  {
    var services = new ServiceCollection();
    services.AddLogging();
    services.AddTermBladeRazor();
    services.Configure<TermBladeRazorOptions>(options =>
    {
      options.Testing = true;
      options.TestingWidth = width;
      options.TestingHeight = height;
    });
    _services = services.BuildServiceProvider();
    _terminal = _services.GetRequiredService<TermBladeAppContext>().Renderer;
    _terminal.Root.FlexDirection = FlexDirection.Column;
    _terminal.SetBackgroundColor("#1a1b26");
    _components = _services.GetRequiredService<NoopComponentRenderer>();
  }

  internal static async Task<BrowserApplication?> OpenAsync(string name, int width, int height)
  {
    Func<NoopComponentRenderer, Task>? mount = name.ToLowerInvariant() switch
    {
      "starter" => renderer => renderer.MountComponentAsync<Starter>(),
      "dashboard" => renderer => renderer.MountComponentAsync<TutorialDashboardSample>(),
      "todo" => renderer => renderer.MountComponentAsync<TodoSample>(),
      _ => ComponentPreviewService.Find(name)
    };
    if (mount == null) return null;
    var app = new BrowserApplication(width, height);
    try
    {
      await mount(app._components);
      await app._components.Dispatcher.InvokeAsync(() =>
      {
        if (app._terminal.CurrentFocus == null) FocusFirst(app._terminal.Root);
      });
      return app;
    }
    catch
    {
      await app.DisposeAsync();
      throw;
    }
  }

  private static bool FocusFirst(Renderable node)
  {
    if (!node.Visible) return false;
    if (node.Focusable)
    {
      node.Focus();
      if (node.Focused) return true;
    }
    foreach (var child in node.GetChildren())
      if (FocusFirst(child)) return true;
    return false;
  }

  internal Task<string> FrameAsync(int width, int height, string input = "")
  {
    ObjectDisposedException.ThrowIf(_disposed, this);
    return _components.Dispatcher.InvokeAsync(() =>
    {
      _terminal.ApplySize(new CliRenderer.ConsoleSize(width, height));
      if (input.Length != 0)
      {
        foreach (var item in _parser.Feed(Encoding.UTF8.GetBytes(input)))
          if (item is KeyEvent key) Send(key);
        if (input == "\x1b")
          foreach (var item in _parser.FlushPending())
            if (item is KeyEvent key) Send(key);
      }
      _output.GetStringBuilder().Clear();
      _terminal.RenderFrame(_output);
      return _output.ToString();
    });
  }

  private void Send(KeyEvent key)
  {
    if (key.Name == "ctrl+c") return;
    _terminal.KeyInput.EmitKey(key);
    _terminal.DispatchKey(key);
  }

  public async ValueTask DisposeAsync()
  {
    if (_disposed) return;
    _disposed = true;
    await _services.DisposeAsync();
    _output.Dispose();
  }
}
