using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using TermBlade.Core.Buffer;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using TermBlade.Core.Ansi;
using TermBlade.Core.Input;
using TermBlade.Core.Layout;
using TermBlade.Core.Renderables;
using SysConsole = System.Console;
using SysEncoding = System.Text.Encoding;

namespace TermBlade.Core.Rendering;

/// <summary>
/// Settings copied by the renderer before starting its threads.
/// </summary>
public class CliRendererConfig
{
  /// <summary>
  /// Close the session when the user presses Ctrl+C.
  /// </summary>
  public bool ExitOnCtrlC { get; set; } = true;
  /// <summary>
  /// Sets the positive target frame rate. The default is 30. The minimum loop interval is one millisecond.
  /// </summary>
  public int TargetFps { get; set; } = 30;
  /// <summary>
  /// Skip terminal setup and worker threads when enabled.
  /// </summary>
  public bool Testing { get; set; } = false;
  /// <summary>
  /// Test terminal width in columns. Defaults to 80.
  /// </summary>
  public int? TestingWidth { get; set; }
  /// <summary>
  /// Test terminal height in rows. Defaults to 24.
  /// </summary>
  public int? TestingHeight { get; set; }
  /// <summary>
  /// Named color or RGB/RGBA hex digits, optionally prefixed with #. Defaults to black.
  /// </summary>
  public string? BackgroundColor { get; set; }
}

internal enum FocusResult
{
  Rejected,
  Acquired,
  AlreadyEstablished
}

/// <summary>
/// New terminal size reported by the render loop.
/// </summary>
public class ResizeEventArgs : EventArgs
{
  /// <summary>
  /// Gets the width.
  /// </summary>
  public int Width { get; }
  /// <summary>
  /// Gets the height.
  /// </summary>
  public int Height { get; }
  /// <summary>
  /// Resize event args.
  /// </summary>
  /// <param name="w">The w value.</param>
  /// <param name="h">The h value.</param>
  public ResizeEventArgs(int w, int h) { Width = w; Height = h; }
}

/// <summary>
/// Runs layout, rendering and input for a terminal session. Dispose after Start returns.
/// </summary>
public partial class CliRenderer : IDisposable
{
  internal readonly record struct ConsoleSize(int Width, int Height);
  [GeneratedRegex(@"\x1b\[8;(?<rows>\d+);(?<cols>\d+)t")]
  private static partial Regex TerminalSizeReportRegex();
  private const int StdinSequenceTimeoutMilliseconds = 100;

  /// <summary>
  /// Gets or sets the terminal width.
  /// </summary>
  public int TerminalWidth { get; private set; }
  /// <summary>
  /// Gets or sets the terminal height.
  /// </summary>
  public int TerminalHeight { get; private set; }
  /// <summary>
  /// Top-level container for the active renderable tree.
  /// </summary>
  public RootRenderable Root { get; private set; }
  /// <summary>
  /// Dispatches keyboard and mouse events on the input thread.
  /// </summary>
  public KeyHandler KeyInput { get; } = new();

  /// <summary>
  /// Raised when the terminal dimensions change.
  /// </summary>
  public event EventHandler<ResizeEventArgs>? Resize;

  private readonly bool _testing;
  private readonly bool _exitOnCtrlC;
  private readonly int _intervalMs;
  private readonly StringBuilder _output = new();
  private RenderBuffer? _backBuffer;
  private ExceptionDispatchInfo? _renderFailure;
  private RenderBuffer? _prevBuffer;
  private volatile bool _running;
  private volatile bool _disposed;
  private Rgba _backgroundColor;
  private Thread? _stdinThread;
  private Thread? _renderThread;
  private readonly AutoResetEvent _renderSignal;
  private readonly object _renderLock = new();
  private readonly object _stdinDispatchLock = new();
  private DateTime _lastFrame = DateTime.UtcNow;
  private IDisposable? _sigwinchReg;

  /// <summary>
  /// Captures the renderer settings without changing terminal modes or starting threads.
  /// </summary>
  /// <param name="config">Options to copy. Null selects the defaults.</param>
  /// <exception cref="ArgumentOutOfRangeException">FPS or terminal dimensions are invalid.</exception>
  /// <exception cref="ArgumentException">The background is neither a supported color name nor a hex color.</exception>
  public CliRenderer(CliRendererConfig? config = null)
  {
    config ??= new CliRendererConfig();
    if (config.TargetFps <= 0) throw new ArgumentOutOfRangeException(nameof(config.TargetFps));
    _intervalMs = Math.Max(1, 1000 / config.TargetFps);
    _testing = config.Testing;
    _exitOnCtrlC = config.ExitOnCtrlC;
    _backgroundColor = ParseBackground(config.BackgroundColor);

    var testingSize = new ConsoleSize(config.TestingWidth ?? 80, config.TestingHeight ?? 24);
    CellBuffer.ValidateSize(testingSize.Width, testingSize.Height);
    var initialSize = _testing
        ? testingSize
        : GetCurrentConsoleSize(new ConsoleSize(80, 24), queryTerminal: false);
    TerminalWidth = initialSize.Width;
    TerminalHeight = initialSize.Height;

    Root = new RootRenderable(this);
    _renderSignal = new AutoResetEvent(false);
  }

  private static Rgba ParseBackground(string? backgroundColor)
  {
    if (backgroundColor is null) return Rgba.FromInts(0, 0, 0);
    if (Rgba.NamedColor(backgroundColor) is { } named) return named;
    var hex = backgroundColor.AsSpan();
    if (hex.StartsWith('#')) hex = hex[1..];
    if (hex.Length is not (3 or 4 or 6 or 8) || hex.ContainsAnyExcept("0123456789abcdefABCDEF"))
      throw new ArgumentException("Expected a supported color name or RGB/RGBA hex digits.", nameof(backgroundColor));
    return Rgba.FromHex(backgroundColor);
  }

  private static ConsoleSize GetCurrentConsoleSize(ConsoleSize fallback, bool queryTerminal)
    => ResolveConsoleSize(
        ReadDotNetConsoleSize(),
        ReadWindowsConsoleWindowSize(),
        queryTerminal ? ReadTerminalReportedSize() : new ConsoleSize(0, 0),
        fallback);

  internal static ConsoleSize ResolveConsoleSize(ConsoleSize dotNetSize, ConsoleSize nativeSize, ConsoleSize fallback)
    => ResolveConsoleSize(dotNetSize, nativeSize, new ConsoleSize(0, 0), fallback);

  internal static ConsoleSize ResolveConsoleSize(ConsoleSize dotNetSize, ConsoleSize nativeSize, ConsoleSize terminalReportSize, ConsoleSize fallback)
  {
    dotNetSize = ValidOrZero(dotNetSize);
    nativeSize = ValidOrZero(nativeSize);
    terminalReportSize = ValidOrZero(terminalReportSize);

    var width = Math.Max(Math.Max(dotNetSize.Width, nativeSize.Width), terminalReportSize.Width);
    var height = Math.Max(Math.Max(dotNetSize.Height, nativeSize.Height), terminalReportSize.Height);

    return new ConsoleSize(
        width > 0 ? width : Math.Max(1, fallback.Width),
        height > 0 ? height : Math.Max(1, fallback.Height));
  }

  private static ConsoleSize ValidOrZero(ConsoleSize size)
    => size.Width > 0 && size.Height > 0 ? size : new ConsoleSize(0, 0);

  private static ConsoleSize ReadDotNetConsoleSize()
  {
    try
    {
      return new ConsoleSize(Math.Max(1, SysConsole.WindowWidth), Math.Max(1, SysConsole.WindowHeight));
    }
    catch (IOException)
    {
      return new ConsoleSize(0, 0);
    }
    catch (InvalidOperationException)
    {
      return new ConsoleSize(0, 0);
    }
  }

  private static ConsoleSize ReadWindowsConsoleWindowSize()
  {
    if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
      return new ConsoleSize(0, 0);

    var output = GetStdHandle(StdOutputHandle);
    if (!IsValidConsoleHandle(output) || !GetConsoleScreenBufferInfo(output, out var info))
      return new ConsoleSize(0, 0);

    var width = info.Window.Right - info.Window.Left + 1;
    var height = info.Window.Bottom - info.Window.Top + 1;
    return new ConsoleSize(width, height);
  }

  private static ConsoleSize ReadTerminalReportedSize()
  {
    if (SysConsole.IsInputRedirected || SysConsole.IsOutputRedirected)
      return new ConsoleSize(0, 0);

    try
    {
      SysConsole.Write("\x1b[18t");
      SysConsole.Out.Flush();

      var response = new StringBuilder();
      var deadline = DateTime.UtcNow.AddMilliseconds(80);
      while (DateTime.UtcNow < deadline)
      {
        while (SysConsole.KeyAvailable)
        {
          var key = SysConsole.ReadKey(intercept: true);
          if (key.KeyChar != '\0')
            response.Append(key.KeyChar);

          if (TryParseTerminalSizeReport(response.ToString(), out var size))
            return size;
        }

        Thread.Sleep(1);
      }
    }
    catch
    {
      return new ConsoleSize(0, 0);
    }

    return new ConsoleSize(0, 0);
  }

  internal static bool TryParseTerminalSizeReport(string value, out ConsoleSize size)
  {
    var match = TerminalSizeReportRegex().Match(value);
    if (!match.Success ||
        !int.TryParse(match.Groups["rows"].Value, out var rows) ||
        !int.TryParse(match.Groups["cols"].Value, out var cols) ||
        rows <= 0 ||
        cols <= 0)
    {
      size = default;
      return false;
    }

    size = new ConsoleSize(cols, rows);
    return true;
  }

  /// <summary>
  /// Gets or sets the current focus.
  /// </summary>
  public Renderable? CurrentFocus { get; private set; }

  internal FocusResult OnRenderableFocused(Renderable r)
  {
    if (_disposed || !r.CanBeFocusedBy(this)) return FocusResult.Rejected;

    if (CurrentFocus != null && CurrentFocus != r)
    {
      var prev = CurrentFocus;
      CurrentFocus = null; // prevent re-entry before Blur emits
      if (!BlurPreviousFocus(prev) || !r.CanBeFocusedBy(this)) return FocusResult.Rejected;
      if (ReferenceEquals(CurrentFocus, r)) return FocusResult.AlreadyEstablished;
      if (CurrentFocus != null) return FocusResult.Rejected;
    }

    CurrentFocus = r;
    return FocusResult.Acquired;
  }

  internal bool IsCurrentFocus(Renderable r)
    => ReferenceEquals(CurrentFocus, r);

  private bool BlurPreviousFocus(Renderable previous)
  {
    previous.Blur();
    // Blur handlers can synchronously dispose the renderer.
    return !_disposed;
  }

  internal void DispatchKey(KeyEvent key)
  {
    if (_disposed) return;
    if (_exitOnCtrlC && key.Name == "ctrl+c")
      Destroy();
    if (!key.DefaultPrevented)
      CurrentFocus?.HandleKey(key);
  }

  internal void OnRenderableBlurred(Renderable r)
  {
    if (CurrentFocus == r)
      CurrentFocus = null;
  }

  /// <summary>
  /// Set background color.
  /// </summary>
  /// <param name="color">The color value.</param>
  public void SetBackgroundColor(string color)
  {
    _backgroundColor = Rgba.FromCss(color);
  }

  /// <summary>
  /// Wake the rendering thread before its next scheduled frame.
  /// </summary>
  public void RequestRender()
  {
    if (_disposed) return;
    try
    {
      _renderSignal.Set();
    }
    catch (ObjectDisposedException)
    {
      // A concurrent disposal can close the signal after the disposed check.
    }
  }

  internal void RegisterRenderable(Renderable r)
  {
    // Called when renderables register themselves
  }

  /// <summary>
  /// Runs the terminal loop until stopped. If a frame fails, restores the terminal and
  /// rethrows the original exception on the calling thread. Component failures include
  /// the renderable ID in <c>Exception.Data["TermBlade.Renderable"]</c>.
  /// </summary>
  public void Start()
  {
    if (_disposed) return;
    _running = true;

    if (!_testing)
    {
      SysConsole.OutputEncoding = Encoding.UTF8;
      SetRawMode(true);
      SysConsole.Write(AnsiCodes.SwitchToAlternate);
      SysConsole.Write(AnsiCodes.HideCursor);
      SysConsole.Write(AnsiCodes.ClearAndHome);
      // Disable autowrap so writing to the last terminal cell doesn't cause a scroll
      SysConsole.Write("\x1b[?7l");
      // Enable mouse
      SysConsole.Write("\x1b[?1000h\x1b[?1002h\x1b[?1006h");
      SysConsole.Out.Flush();
      // Unix already reports its PTY size via WindowWidth and WindowHeight.
      // Console.ReadKey would take over the native terminal settings.
      RefreshConsoleSize(queryTerminal: OperatingSystem.IsWindows());

      // SIGWINCH
      if (!OperatingSystem.IsWindows())
      {
        try
        {
          _sigwinchReg = PosixSignalRegistration.Create(PosixSignal.SIGWINCH, _ =>
          {
            RequestRender();
          });
        }
        catch { /* not on Unix, ignore */ }
      }

      _renderThread = new Thread(RenderLoop) { IsBackground = true, Name = "termblade-render" };
      _renderThread.Start();

      // Stdin reader thread
      _stdinThread = new Thread(StdinLoop) { IsBackground = true, Name = "termblade-stdin" };
      _stdinThread.Start();
    }

    KeyInput.On("keypress", (object? data) =>
    {
      if (data is KeyEvent key)
        DispatchKey(key);
    });

    KeyInput.On("mouse", (object? data) =>
    {
      if (data is not MouseEvent mouse) return;

      if (mouse.Button is MouseButton.WheelUp or MouseButton.WheelDown)
      {
        // Scroll goes to the renderable under the cursor (like the original),
        // falling back to the focused renderable when there is no hit.
        var scrollTarget = HitTest(mouse.X, mouse.Y) ?? CurrentFocus;
        scrollTarget?.HandleMouse(mouse);
      }
      else if (mouse.Pressed && mouse.Button == MouseButton.Left)
      {
        if (CurrentFocus is TermBlade.Core.Renderables.ScrollBoxRenderable { IsDraggingScrollbar: true } scrollBox)
        {
          scrollBox.HandleMouse(mouse);
          return;
        }

        var target = HitTest(mouse.X, mouse.Y);
        if (target != null)
        {
          // Walk up the parent chain to focus the nearest focusable ancestor
          // (mirrors the original TypeScript autoFocus behaviour).
          var focusTarget = target;
          while (focusTarget != null && !focusTarget.Focusable)
            focusTarget = focusTarget.Parent;
          focusTarget?.Focus();
          target.HandleMouse(mouse);
        }
        else
        {
          // Click on nothing — blur current focus
          CurrentFocus?.Blur();
        }
      }
      else if (mouse.Button == MouseButton.Left)
      {
        CurrentFocus?.HandleMouse(mouse);
      }
      else
      {
        CurrentFocus?.HandleMouse(mouse);
      }
    });

    RequestRender();

    // Block until stopped
    while (_running && !_disposed)
      Thread.Sleep(50);

    if (_renderFailure is { } failure)
    {
      Dispose();
      failure.Throw();
    }
  }

  /// <summary>
  /// Signal the loop to exit. Dispose to release the terminal modes.
  /// </summary>
  public void Stop()
  {
    _running = false;
  }

  /// <summary>
  /// Stop the loop and dispose the terminal session.
  /// </summary>
  public void Destroy() => Dispose(true);

  /// <summary>Releases owned resources when disposing is true. Repeated calls have no effect.</summary>
  protected virtual void Dispose(bool disposing)
  {
    if (_disposed) return;
    _disposed = true;
    _running = false;

    if (!disposing)
      return;

    _renderSignal.Set();
    _sigwinchReg?.Dispose();

    if (Thread.CurrentThread != _renderThread) _renderThread?.Join(TimeSpan.FromSeconds(1));
    if (Thread.CurrentThread != _stdinThread) _stdinThread?.Join(TimeSpan.FromSeconds(1));

    try
    {
      try
      {
        CurrentFocus?.Blur();
      }
      finally
      {
        Root.Destroy();
      }
    }
    finally
    {
      _prevBuffer = _backBuffer = null;
      _renderSignal.Dispose();

      if (!_testing)
      {
        // Disable mouse
        SysConsole.Write("\x1b[?1000l\x1b[?1002l\x1b[?1006l");
        // Re-enable autowrap
        SysConsole.Write("\x1b[?7h");
        SysConsole.Write(AnsiCodes.ShowCursor);
        SysConsole.Write(AnsiCodes.SwitchToMain);
        SysConsole.Write(AnsiCodes.Reset);
        SysConsole.Out.Flush();
        SetRawMode(false);
      }
    }
  }

  /// <summary>
  /// Stop the worker threads and restore terminal modes. Repeated calls have no effect.
  /// </summary>
  public void Dispose()
  {
    Dispose(true);
    GC.SuppressFinalize(this);
  }

  internal void RenderFrame(TextWriter output)
  {
    lock (_renderLock)
    {
      var now = DateTime.UtcNow;
      double deltaTime = (now - _lastFrame).TotalSeconds;
      _lastFrame = now;

      var buffer = _backBuffer;
      if (buffer == null || buffer.Width != TerminalWidth || buffer.Height != TerminalHeight)
        buffer = new RenderBuffer(TerminalWidth, TerminalHeight);
      buffer.SetClipRegion(null, null, null, null);
      buffer.Clear(_backgroundColor);
      FlexLayout.Calculate(Root.LayoutNode, TerminalWidth, TerminalHeight);
      Root.Render(buffer, deltaTime);
      EmitDiff(buffer, output);
      _backBuffer = _prevBuffer;
      _prevBuffer = buffer;
    }
  }

  private bool WaitForFrame()
  {
    // Disposal signals the event before joining this thread.
    try
    {
      _renderSignal.WaitOne(_intervalMs);
    }
    catch (ObjectDisposedException) when (_disposed)
    {
      return false;
    }
    return _running && !_disposed;
  }

  private void RenderLoop()
  {
    while (WaitForFrame())
    {
      try
      {
        RefreshConsoleSize(queryTerminal: false);
        RenderFrame(SysConsole.Out);
      }
      catch (Exception error)
      {
        _renderFailure = ExceptionDispatchInfo.Capture(error);
        _running = false;
        return;
      }
    }
  }

  private void EmitDiff(RenderBuffer next, TextWriter output)
  {
    var sb = _output.Clear();

    var diff = new FrameDiff(sb);
    for (int y = 0; y < next.Height; y++)
      for (int x = 0; x < next.Width; x++)
        diff.Append(x, y, next.GetCell(x, y)!.Value, _prevBuffer?.GetCell(x, y));

    if (sb.Length > 0)
    {
      output.Write(sb);
      output.Flush();
    }
  }

  private void StdinLoop()
  {
    if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
    {
      StdinLoopWindows();
      return;
    }

    var parser = new StdinParser();
    // Read raw bytes without the managed console's line editor and echo.
    using var stdin = new Microsoft.Win32.SafeHandles.SafeFileHandle(IntPtr.Zero, ownsHandle: false);
    using var stream = new FileStream(stdin, FileAccess.Read, bufferSize: 1);
    var buf = new byte[256];
    var timeoutLock = new object();
    Timer? sequenceTimeout = null;

    void ScheduleSequenceTimeout()
    {
      var version = parser.PendingInputVersion;
      var hasPendingInput = parser.HasPendingInput;
      lock (timeoutLock)
      {
        sequenceTimeout?.Dispose();
        sequenceTimeout = hasPendingInput
            ? new Timer(FlushPendingInput, version, StdinSequenceTimeoutMilliseconds, Timeout.Infinite)
            : null;
      }
    }

    void FlushPendingInput(object? state)
    {
      if (!_running || _disposed || state is not long version) return;
      try
      {
        lock (_stdinDispatchLock)
          DispatchInputEvents(parser.FlushPending(version));
      }
      catch
      {
        // Input callbacks must not terminate the renderer's timer thread.
      }
    }

    while (_running && !_disposed)
    {
      try
      {
        int n = stream.Read(buf, 0, buf.Length);
        if (n <= 0) { Thread.Sleep(1); continue; }

        lock (_stdinDispatchLock)
        {
          var events = parser.Feed(buf.AsSpan(0, n));
          ScheduleSequenceTimeout();
          DispatchInputEvents(events);
        }
      }
      catch { Thread.Sleep(10); }
    }

    lock (timeoutLock)
    {
      sequenceTimeout?.Dispose();
      sequenceTimeout = null;
    }
  }

  internal void DispatchInputEvents(IEnumerable<object> events)
  {
    foreach (var input in events)
    {
      if (_disposed) break;
      if (input is KeyEvent key)
        KeyInput.EmitKey(key);
      else if (input is MouseEvent mouse)
        KeyInput.EmitMouse(mouse);
    }
  }

  private void StdinLoopWindows()
  {
    var input = GetStdHandle(StdInputHandle);
    if (IsValidConsoleHandle(input) && GetConsoleMode(input, out _))
    {
      StdinLoopWindowsConsoleInput(input);
      return;
    }

    while (_running && !_disposed)
    {
      try
      {
        if (!SysConsole.KeyAvailable)
        {
          Thread.Sleep(5);
          continue;
        }

        var keyInfo = SysConsole.ReadKey(intercept: true);
        var key = DecodeWindowsKey(keyInfo);
        if (key != null)
          KeyInput.EmitKey(key);
      }
      catch { Thread.Sleep(10); }
    }
  }

  private void StdinLoopWindowsConsoleInput(IntPtr input)
  {
    var records = new InputRecord[16];

    while (_running && !_disposed)
    {
      try
      {
        if (!ReadConsoleInput(input, records, (uint)records.Length, out var read) || read == 0)
        {
          Thread.Sleep(5);
          continue;
        }

        for (int i = 0; i < read; i++)
        {
          var record = records[i];
          switch (record.EventType)
          {
            case KeyEventRecordType:
              var key = ParseWindowsKeyRecord(record.KeyEvent);
              if (key != null)
                KeyInput.EmitKey(key);
              break;
            case MouseEventRecordType:
              var mouse = ParseWindowsMouseRecord(record.MouseEvent);
              if (mouse != null)
                KeyInput.EmitMouse(mouse);
              break;
          }
        }
      }
      catch { Thread.Sleep(10); }
    }
  }

  private char _pendingHighSurrogate;

  internal KeyEvent? DecodeWindowsKey(ConsoleKeyInfo keyInfo)
  {
    char high = _pendingHighSurrogate;
    _pendingHighSurrogate = default;
    if (char.IsHighSurrogate(keyInfo.KeyChar))
    {
      _pendingHighSurrogate = keyInfo.KeyChar;
      return null;
    }
    if (!char.IsLowSurrogate(keyInfo.KeyChar)) return ParseWindowsKey(keyInfo);
    if (!char.IsHighSurrogate(high)) return null;
    string text = new([high, keyInfo.KeyChar]);
    return new KeyEvent
    {
      Name = text,
      Key = text,
      Ctrl = keyInfo.Modifiers.HasFlag(ConsoleModifiers.Control),
      Alt = keyInfo.Modifiers.HasFlag(ConsoleModifiers.Alt),
      Shift = keyInfo.Modifiers.HasFlag(ConsoleModifiers.Shift)
    };
  }

  internal static KeyEvent? ParseWindowsKey(ConsoleKeyInfo keyInfo)
  {
    bool ctrl = (keyInfo.Modifiers & ConsoleModifiers.Control) != 0;
    bool alt = (keyInfo.Modifiers & ConsoleModifiers.Alt) != 0;
    bool shift = (keyInfo.Modifiers & ConsoleModifiers.Shift) != 0;

    string? name = keyInfo.Key switch
    {
      ConsoleKey.Backspace => "backspace",
      ConsoleKey.Enter => "return",
      ConsoleKey.Escape => "escape",
      ConsoleKey.Tab => shift ? "shift+tab" : "tab",
      ConsoleKey.LeftArrow => "left",
      ConsoleKey.RightArrow => "right",
      ConsoleKey.UpArrow => "up",
      ConsoleKey.DownArrow => "down",
      ConsoleKey.Home => "home",
      ConsoleKey.End => "end",
      ConsoleKey.Delete => "delete",
      ConsoleKey.Insert => "insert",
      ConsoleKey.PageUp => "pageup",
      ConsoleKey.PageDown => "pagedown",
      >= ConsoleKey.F1 and <= ConsoleKey.F12 => $"f{keyInfo.Key - ConsoleKey.F1 + 1}",
      _ => null
    };

    char? ch = keyInfo.KeyChar == '\0' ? null : keyInfo.KeyChar;

    if (name == null && ch.HasValue && !char.IsControl(ch.Value))
      name = char.ToLowerInvariant(ch.Value).ToString();

    if (name == null && ctrl && keyInfo.Key >= ConsoleKey.A && keyInfo.Key <= ConsoleKey.Z)
      name = $"ctrl+{char.ToLowerInvariant((char)keyInfo.Key)}";

    if (name == null)
      return null;

    if (ctrl && ch.HasValue && char.IsLetter(ch.Value))
      name = $"ctrl+{char.ToLowerInvariant(ch.Value)}";
    else if (alt)
      name = $"alt+{name}";

    return new KeyEvent
    {
      Name = name,
      Key = name,
      Ctrl = ctrl,
      Alt = alt,
      Meta = alt,
      Shift = shift,
      Char = ch
    };
  }

  private KeyEvent? ParseWindowsKeyRecord(KeyEventRecord record)
  {
    if (!record.KeyDown)
      return null;

    var key = (ConsoleKey)record.VirtualKeyCode;
    var keyChar = record.UnicodeChar;
    bool shift = (record.ControlKeyState & ShiftPressed) != 0;
    bool alt = (record.ControlKeyState & (LeftAltPressed | RightAltPressed)) != 0;
    bool ctrl = (record.ControlKeyState & (LeftCtrlPressed | RightCtrlPressed)) != 0;

    return DecodeWindowsKey(new ConsoleKeyInfo(keyChar, key, shift, alt, ctrl));
  }

  private static MouseEvent? ParseWindowsMouseRecord(MouseEventRecord record)
  {
    const int wheelDelta = 120;

    if ((record.EventFlags & MouseWheeled) != 0)
    {
      int delta = unchecked((short)((record.ButtonState >> 16) & 0xffff));
      if (delta == 0) return null;

      return new MouseEvent
      {
        X = record.MousePosition.X,
        Y = record.MousePosition.Y,
        Button = delta / wheelDelta > 0 ? MouseButton.WheelUp : MouseButton.WheelDown,
        Pressed = true,
        Ctrl = (record.ControlKeyState & (LeftCtrlPressed | RightCtrlPressed)) != 0,
        Alt = (record.ControlKeyState & (LeftAltPressed | RightAltPressed)) != 0,
        Shift = (record.ControlKeyState & ShiftPressed) != 0
      };
    }

    if ((record.EventFlags & MouseMoved) != 0)
    {
      // Emit drag events when the left button is held; ignore pure hover moves
      if ((record.ButtonState & FromLeft1stButtonPressed) != 0)
      {
        return new MouseEvent
        {
          X = record.MousePosition.X,
          Y = record.MousePosition.Y,
          Button = MouseButton.Left,
          Pressed = true,
          Ctrl = (record.ControlKeyState & (LeftCtrlPressed | RightCtrlPressed)) != 0,
          Alt = (record.ControlKeyState & (LeftAltPressed | RightAltPressed)) != 0,
          Shift = (record.ControlKeyState & ShiftPressed) != 0
        };
      }
      return null;
    }

    if ((record.ButtonState & FromLeft1stButtonPressed) != 0)
    {
      return new MouseEvent
      {
        X = record.MousePosition.X,
        Y = record.MousePosition.Y,
        Button = MouseButton.Left,
        Pressed = true,
        Ctrl = (record.ControlKeyState & (LeftCtrlPressed | RightCtrlPressed)) != 0,
        Alt = (record.ControlKeyState & (LeftAltPressed | RightAltPressed)) != 0,
        Shift = (record.ControlKeyState & ShiftPressed) != 0
      };
    }

    return new MouseEvent
    {
      X = record.MousePosition.X,
      Y = record.MousePosition.Y,
      Button = MouseButton.Left,
      Pressed = false,
      Ctrl = (record.ControlKeyState & (LeftCtrlPressed | RightCtrlPressed)) != 0,
      Alt = (record.ControlKeyState & (LeftAltPressed | RightAltPressed)) != 0,
      Shift = (record.ControlKeyState & ShiftPressed) != 0
    };
  }

  private void RefreshConsoleSize(bool queryTerminal)
  {
    var size = GetCurrentConsoleSize(new ConsoleSize(TerminalWidth, TerminalHeight), queryTerminal);
    if (size.Width != TerminalWidth || size.Height != TerminalHeight)
    {
      TerminalWidth = size.Width;
      TerminalHeight = size.Height;
      Root.UpdateSize(size.Width, size.Height);
      _prevBuffer = null;
      Resize?.Invoke(this, new ResizeEventArgs(size.Width, size.Height));
    }
  }

  private Renderable? HitTest(int x, int y) => HitTestNode(Root, x, y);

  private static Renderable? HitTestNode(Renderable node, int x, int y)
  {
    if (!node.Visible) return null;

    int nx = node.ScreenX, ny = node.ScreenY;
    int nw = node.ComputedWidth, nh = node.ComputedHeight;
    if (nw <= 0 || nh <= 0) return null;
    if (x < nx || x >= nx + nw || y < ny || y >= ny + nh) return null;

    if (node is TermBlade.Core.Renderables.ScrollBoxRenderable scrollBox && scrollBox.IsOnScrollbar(x, y))
      return scrollBox;

    // Check children in reverse z-order (topmost first)
    foreach (var child in node.GetChildren().OrderByDescending(c => c.ZIndex))
    {
      var hit = HitTestNode(child, x, y);
      if (hit != null) return hit;
    }

    return node.Focusable ? node : null;
  }

  // ── raw mode (Unix) ───────────────────────────────────────────────────────

  private static void SetRawMode(bool enable)
  {
    if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
      SetRawModeWindows(enable);
    else
      SetRawModeUnix(enable);
  }

  // -- raw mode (Windows) ---------------------------------------------------

  private static readonly IntPtr InvalidHandleValue = new(-1);

  private const int StdInputHandle = -10;
  private const int StdOutputHandle = -11;

  private const uint EnableProcessedInput = 0x0001;
  private const uint EnableLineInput = 0x0002;
  private const uint EnableEchoInput = 0x0004;
  private const uint EnableWindowInput = 0x0008;
  private const uint EnableMouseInput = 0x0010;
  private const uint EnableQuickEditMode = 0x0040;
  private const uint EnableExtendedFlags = 0x0080;
  private const uint EnableProcessedOutput = 0x0001;
  private const uint EnableVirtualTerminalProcessing = 0x0004;

  private static uint _savedWindowsInputMode;
  private static uint _savedWindowsOutputMode;
  private static bool _windowsInputModeSaved;
  private static bool _windowsOutputModeSaved;

  [DllImport("kernel32.dll", SetLastError = true)]
  private static extern IntPtr GetStdHandle(int nStdHandle);

  [DllImport("kernel32.dll", SetLastError = true)]
  private static extern bool GetConsoleMode(IntPtr hConsoleHandle, out uint lpMode);

  [DllImport("kernel32.dll", SetLastError = true)]
  private static extern bool SetConsoleMode(IntPtr hConsoleHandle, uint dwMode);

  [DllImport("kernel32.dll", SetLastError = true)]
  private static extern bool GetConsoleScreenBufferInfo(IntPtr hConsoleOutput, out ConsoleScreenBufferInfo lpConsoleScreenBufferInfo);

  [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
  private static extern bool ReadConsoleInput(
      IntPtr hConsoleInput,
      [Out] InputRecord[] lpBuffer,
      uint nLength,
      out uint lpNumberOfEventsRead);

  private const ushort KeyEventRecordType = 0x0001;
  private const ushort MouseEventRecordType = 0x0002;

  private const uint FromLeft1stButtonPressed = 0x0001;
  private const uint MouseMoved = 0x0001;
  private const uint MouseWheeled = 0x0004;

  private const uint RightAltPressed = 0x0001;
  private const uint LeftAltPressed = 0x0002;
  private const uint RightCtrlPressed = 0x0004;
  private const uint LeftCtrlPressed = 0x0008;
  private const uint ShiftPressed = 0x0010;

  [StructLayout(LayoutKind.Sequential)]
  private struct Coord
  {
    /// <summary>
    /// Gets the x.
    /// </summary>
    public short X;
    /// <summary>
    /// Gets the y.
    /// </summary>
    public short Y;
  }

  [StructLayout(LayoutKind.Sequential)]
  private struct SmallRect
  {
    /// <summary>
    /// Gets the left.
    /// </summary>
    public short Left;
    /// <summary>
    /// Gets the top.
    /// </summary>
    public short Top;
    /// <summary>
    /// Gets the right.
    /// </summary>
    public short Right;
    /// <summary>
    /// Gets the bottom.
    /// </summary>
    public short Bottom;
  }

  [StructLayout(LayoutKind.Sequential)]
  private struct ConsoleScreenBufferInfo
  {
    /// <summary>
    /// Gets the size.
    /// </summary>
    public Coord Size;
    /// <summary>
    /// Gets the cursor position.
    /// </summary>
    public Coord CursorPosition;
    /// <summary>
    /// Gets the attributes.
    /// </summary>
    public short Attributes;
    /// <summary>
    /// Gets the window.
    /// </summary>
    public SmallRect Window;
    /// <summary>
    /// Gets the maximum window size.
    /// </summary>
    public Coord MaximumWindowSize;
  }

  [StructLayout(LayoutKind.Explicit, CharSet = CharSet.Unicode)]
  private struct InputRecord
  {
    [FieldOffset(0)] public ushort EventType;
    [FieldOffset(4)] public KeyEventRecord KeyEvent;
    [FieldOffset(4)] public MouseEventRecord MouseEvent;
  }

  [StructLayout(LayoutKind.Explicit, CharSet = CharSet.Unicode)]
  private struct KeyEventRecord
  {
    [FieldOffset(0)] public bool KeyDown;
    [FieldOffset(4)] public ushort RepeatCount;
    [FieldOffset(6)] public ushort VirtualKeyCode;
    [FieldOffset(8)] public ushort VirtualScanCode;
    [FieldOffset(10)] public char UnicodeChar;
    [FieldOffset(12)] public uint ControlKeyState;
  }

  [StructLayout(LayoutKind.Sequential)]
  private struct MouseEventRecord
  {
    /// <summary>
    /// Gets the mouse position.
    /// </summary>
    public Coord MousePosition;
    /// <summary>
    /// Gets the button state.
    /// </summary>
    public uint ButtonState;
    /// <summary>
    /// Gets the control key state.
    /// </summary>
    public uint ControlKeyState;
    /// <summary>
    /// Gets the event flags.
    /// </summary>
    public uint EventFlags;
  }

  private static void SetRawModeWindows(bool enable)
  {
    try
    {
      var input = GetStdHandle(StdInputHandle);
      var output = GetStdHandle(StdOutputHandle);

      if (enable)
      {
        if (IsValidConsoleHandle(input) && GetConsoleMode(input, out var inputMode))
        {
          if (!_windowsInputModeSaved)
          {
            _savedWindowsInputMode = inputMode;
            _windowsInputModeSaved = true;
          }

          SetConsoleMode(input, BuildWindowsRawInputMode(inputMode));
        }

        if (IsValidConsoleHandle(output) && GetConsoleMode(output, out var outputMode))
        {
          if (!_windowsOutputModeSaved)
          {
            _savedWindowsOutputMode = outputMode;
            _windowsOutputModeSaved = true;
          }

          SetConsoleMode(output, BuildWindowsRawOutputMode(outputMode));
        }
      }
      else
      {
        if (_windowsInputModeSaved && IsValidConsoleHandle(input))
          SetConsoleMode(input, _savedWindowsInputMode);

        if (_windowsOutputModeSaved && IsValidConsoleHandle(output))
          SetConsoleMode(output, _savedWindowsOutputMode);
      }
    }
    catch { /* ignore in non-console hosts */ }
  }

  private static bool IsValidConsoleHandle(IntPtr handle)
      => handle != IntPtr.Zero && handle != InvalidHandleValue;

  internal static uint BuildWindowsRawInputMode(uint mode)
  {
    mode &= ~(EnableEchoInput | EnableLineInput | EnableProcessedInput | EnableQuickEditMode);
    mode |= EnableExtendedFlags | EnableMouseInput | EnableWindowInput;
    return mode;
  }

  internal static uint BuildWindowsRawOutputMode(uint mode)
  {
    mode |= EnableProcessedOutput | EnableVirtualTerminalProcessing;
    return mode;
  }

  // Use raw pointers so the buffer size and platform-specific flag widths match
  // the native termios ABI.
  [DllImport("libc", EntryPoint = "tcgetattr", SetLastError = true)]
  private static extern int TcGetAttrPtr(int fd, IntPtr termios);

  [DllImport("libc", EntryPoint = "tcsetattr", SetLastError = true)]
  private static extern int TcSetAttrPtr(int fd, int action, IntPtr termios);

  // c_lflag bits — ECHO is 0x8 on both; the rest differ between platforms.
  private const ulong ECHO = 0x8;
  private const ulong ICANON_LINUX = 0x2; private const ulong ISIG_LINUX = 0x1; private const ulong IEXTEN_LINUX = 0x8000;
  private const ulong ICANON_MAC = 0x100; private const ulong ISIG_MAC = 0x80; private const ulong IEXTEN_MAC = 0x400;

  // c_iflag bits — ICRNL is 0x100 on both; IXON differs.
  private const ulong ICRNL = 0x100;
  private const ulong IXON_LINUX = 0x400;
  private const ulong IXON_MAC = 0x200;

  private static byte[]? _savedTermiosBytes;
  private static bool _termiosSaved;

  internal static void SetRawModeUnix(bool enable, int fd = 0)
    => SetRawModeUnix(enable, fd, TcGetAttrPtr, TcSetAttrPtr);

  // Native delegates keep the rollback path exercisable with a real PTY while
  // simulating a tcsetattr error after the kernel has applied the raw settings.
  internal static void SetRawModeUnix(
    bool enable,
    int fd,
    Func<int, IntPtr, int> tcGetAttr,
    Func<int, int, IntPtr, int> tcSetAttr)
  {
    try
    {
      bool isMac = RuntimeInformation.IsOSPlatform(OSPlatform.OSX);
      var layout = UnixTermiosLayout.ForPlatform(isMac);

      if (enable)
      {
        var buffer = Marshal.AllocHGlobal(layout.Size);
        try
        {
          for (int i = 0; i < layout.Size; i++)
            Marshal.WriteByte(buffer, i, 0);

          if (tcGetAttr(fd, buffer) != 0)
            return;

          var currentBytes = new byte[layout.Size];
          Marshal.Copy(buffer, currentBytes, 0, layout.Size);

          bool alreadySaved = _termiosSaved && _savedTermiosBytes?.Length == layout.Size;
          if (!alreadySaved)
          {
            _savedTermiosBytes = currentBytes;
            _termiosSaved = true;
          }

          ulong localFlagsToClear = isMac
            ? ECHO | ICANON_MAC | ISIG_MAC | IEXTEN_MAC
            : ECHO | ICANON_LINUX | ISIG_LINUX | IEXTEN_LINUX;
          ulong localFlags = ReadTermiosFlags(buffer, layout.LocalFlagsOffset, layout.FlagsWidth);
          WriteTermiosFlags(buffer, layout.LocalFlagsOffset, layout.FlagsWidth, localFlags & ~localFlagsToClear);

          ulong inputFlagsToClear = isMac
            ? IXON_MAC | ICRNL
            : IXON_LINUX | ICRNL;
          ulong inputFlags = ReadTermiosFlags(buffer, layout.InputFlagsOffset, layout.FlagsWidth);
          WriteTermiosFlags(buffer, layout.InputFlagsOffset, layout.FlagsWidth, inputFlags & ~inputFlagsToClear);

          Marshal.WriteByte(buffer, layout.ControlCharactersOffset + layout.VminIndex, 1);
          Marshal.WriteByte(buffer, layout.ControlCharactersOffset + layout.VtimeIndex, 0);

          if (tcSetAttr(fd, 0, buffer) != 0)
          {
            // tcsetattr can fail after a partial change. Restore the snapshot and
            // retain it only when the rollback also fails so disposal can retry.
            Marshal.Copy(currentBytes, 0, buffer, layout.Size);
            if (tcSetAttr(fd, 0, buffer) == 0 && !alreadySaved)
            {
              _savedTermiosBytes = null;
              _termiosSaved = false;
            }
          }
        }
        finally
        {
          Marshal.FreeHGlobal(buffer);
        }
      }
      else if (_termiosSaved && _savedTermiosBytes is { } savedBytes && savedBytes.Length == layout.Size)
      {
        var buffer = Marshal.AllocHGlobal(layout.Size);
        try
        {
          Marshal.Copy(savedBytes, 0, buffer, layout.Size);
          if (tcSetAttr(fd, 0, buffer) == 0)
          {
            _savedTermiosBytes = null;
            _termiosSaved = false;
          }
        }
        finally
        {
          Marshal.FreeHGlobal(buffer);
        }
      }
    }
    catch { /* ignore in non-tty hosts; retain saved state so restore can be retried */ }
  }

  private static ulong ReadTermiosFlags(IntPtr buffer, int offset, int width)
    => width == sizeof(ulong)
      ? unchecked((ulong)Marshal.ReadInt64(buffer, offset))
      : unchecked((uint)Marshal.ReadInt32(buffer, offset));

  private static void WriteTermiosFlags(IntPtr buffer, int offset, int width, ulong value)
  {
    if (width == sizeof(ulong))
      Marshal.WriteInt64(buffer, offset, unchecked((long)value));
    else
      Marshal.WriteInt32(buffer, offset, unchecked((int)value));
  }
}
