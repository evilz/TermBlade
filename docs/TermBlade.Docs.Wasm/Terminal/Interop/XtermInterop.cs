using Microsoft.JSInterop;

namespace TermBlade.Docs.Wasm.Terminal.Interop;

/// <summary>
/// Blazor interop service for xterm.js.
/// Wraps the JavaScript module to provide a clean C# API.
/// </summary>
public sealed class XtermInterop : ITerminalOutput, IAsyncDisposable
{
  private readonly IJSRuntime _js;
  private IJSObjectReference? _module;
  private bool _disposed;

  public XtermInterop(IJSRuntime js)
  {
    _js = js;
  }

  /// <summary>
  /// Initialize the xterm.js terminal in the given HTML element.
  /// </summary>
  public async Task InitAsync<T>(string elementId, DotNetObjectReference<T> dotnetRef) where T : class
  {
    var module = await ImportAsync();
    if (module is not null) await module.InvokeVoidAsync("initTerminal", elementId, dotnetRef);
  }

  /// <summary>
  /// Initialize a read-only xterm.js terminal for embedded documentation previews.
  /// </summary>
  public async Task InitReadOnlyAsync(string elementId)
  {
    var module = await ImportAsync();
    if (module is not null) await module.InvokeVoidAsync("initReadOnlyTerminal", elementId);
  }

  internal async Task<int[]> DimensionsAsync() =>
      _module == null ? [80, 24] : await _module.InvokeAsync<int[]>("dimensions");

  internal async Task NotifyAppAsync(string name)
  {
    if (_module is not null) await _module.InvokeVoidAsync("notifyApp", name);
  }

  internal async Task NotifyReadyAsync()
  {
    if (_module is not null) await _module.InvokeVoidAsync("ready");
  }

  public async Task WriteAsync(string text)
  {
    if (_module is not null)
      await _module.InvokeVoidAsync("write", text);
  }

  public async Task WriteLineAsync(string text)
  {
    if (_module is not null)
      await _module.InvokeVoidAsync("writeln", text);
  }

  public async Task ClearAsync()
  {
    if (_module is not null)
      await _module.InvokeVoidAsync("clear");
  }

  public async Task FocusAsync()
  {
    if (_module is not null)
      await _module.InvokeVoidAsync("focus");
  }

  public async Task FitAsync()
  {
    if (_module is not null)
      await _module.InvokeVoidAsync("fit");
  }

  private async Task<IJSObjectReference?> ImportAsync()
  {
    ObjectDisposedException.ThrowIf(_disposed, this);
    var module = await _js.InvokeAsync<IJSObjectReference>("import", "./dist/terminal.js");
    if (_disposed)
    {
      await module.DisposeAsync();
      return null;
    }
    _module = module;
    return module;
  }

  public async ValueTask DisposeAsync()
  {
    _disposed = true;
    var module = _module;
    _module = null;
    if (module is null) return;
    try
    {
      await module.InvokeVoidAsync("dispose");
    }
    finally
    {
      await module.DisposeAsync();
    }
  }
}
