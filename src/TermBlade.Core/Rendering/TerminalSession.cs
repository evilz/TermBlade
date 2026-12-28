using TermBlade.Core.Ansi;

namespace TermBlade.Core.Rendering;

internal sealed class TerminalSession : IDisposable
{
  internal const string EnterSequence = AnsiCodes.SwitchToAlternate + AnsiCodes.HideCursor +
      AnsiCodes.ClearAndHome + "\x1b[?7l\x1b[?1000h\x1b[?1002h\x1b[?1006h";
  internal const string ExitSequence = "\x1b[?1000l\x1b[?1002l\x1b[?1006l\x1b[?7h" +
      AnsiCodes.ShowCursor + AnsiCodes.SwitchToMain + AnsiCodes.Reset;

  private readonly TextWriter _output;
  private readonly Action<bool> _setRawMode;
  private bool _started;
  private bool _disposed;

  internal TerminalSession(TextWriter output, Action<bool> setRawMode)
  {
    _output = output;
    _setRawMode = setRawMode;
  }

  internal void Start()
  {
    ObjectDisposedException.ThrowIf(_disposed, this);
    if (_started) return;

    try
    {
      _setRawMode(true);
      _output.Write(EnterSequence);
      _output.Flush();
      _started = true;
    }
    catch
    {
      // A partial write may already have hidden the cursor or entered the alternate screen.
      try
      {
        _output.Write(ExitSequence);
        _output.Flush();
      }
      catch (IOException) { /* The output stream may have disconnected. */ }
      finally
      {
        _setRawMode(false);
      }
      throw;
    }
  }

  public void Dispose()
  {
    if (_disposed) return;
    _disposed = true;
    if (!_started) return;

    try
    {
      _output.Write(ExitSequence);
      _output.Flush();
    }
    finally
    {
      _setRawMode(false);
    }
  }
}
