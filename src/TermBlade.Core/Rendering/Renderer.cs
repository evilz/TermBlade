using System;
using System.IO;
using System.Text;
using TermBlade.Core.Ansi;
using TermBlade.Core.Buffer;
using SysConsole = System.Console;

namespace TermBlade.Core.Rendering
{
  /// <summary>
  /// Defines cursor style values.
  /// </summary>
  public enum CursorStyle
  {
    /// <summary>Use a filled character cell.</summary>
    Block,
    /// <summary>Use a vertical bar.</summary>
    Line,
    /// <summary>Underline the current cell.</summary>
    Underline,
    /// <summary>Use the terminal default.</summary>
    Default,
  }

  /// <summary>
  /// Diff-based ANSI terminal renderer.
  /// Maintains a current and next <see cref="CellBuffer"/>; <see cref="Render"/> emits
  /// only the cells that changed since the last frame.
  /// </summary>
  public sealed class Renderer : IDisposable
  {
    /// <summary>
    /// Number of columns in each frame.
    /// </summary>
    public int Width { get; private set; }
    /// <summary>
    /// Number of rows in each frame.
    /// </summary>
    public int Height { get; private set; }
    /// <summary>
    /// Fallback background for a missing cell.
    /// </summary>
    public Rgba BackgroundColor { get; set; } = Rgba.FromInts(0, 0, 0);
    /// <summary>
    /// Switch to the alternate screen during initialization. Set this before calling Initialize.
    /// </summary>
    public bool UseAlternateScreen { get; set; } = true;
    /// <summary>
    /// Skip terminal control and frame output when enabled.
    /// </summary>
    public bool Testing { get; set; }

    private readonly CellBuffer _current;
    private readonly CellBuffer _next;
    private readonly TextWriter _out;
    private readonly StringBuilder _output = new();
    private bool _initialized;
    private bool _disposed;
    private bool? _terminalCursorVisible;
    private (int X, int Y, bool Visible) _cursor = (0, 0, false);

    /// <summary>
    /// Raised after both frame buffers have adopted the new dimensions.
    /// </summary>
    public event EventHandler<(int Width, int Height)>? Resized;

    /// <summary>
    /// Creates two equally sized buffers. Call Initialize before using terminal modes.
    /// </summary>
    /// <param name="width">Positive number of terminal columns.</param>
    /// <param name="height">Positive number of terminal rows.</param>
    /// <param name="output">Destination for ANSI output. Defaults to standard output. The caller owns the writer.</param>
    /// <param name="testing">Disable terminal writes for tests.</param>
    /// <exception cref="ArgumentOutOfRangeException">The dimensions are nonpositive or exceed array limits.</exception>
    public Renderer(int width, int height, TextWriter? output = null, bool testing = false)
    {
      Width = width;
      Height = height;
      Testing = testing;
      _out = output ?? (testing ? TextWriter.Null : SysConsole.Out);
      _current = new CellBuffer(width, height, "renderer-current");
      _next = new CellBuffer(width, height, "renderer-next");
    }

    /// <summary>
    /// Hide the cursor and clear the screen once per session.
    /// </summary>
    public void Initialize()
    {
      if (_initialized || Testing) return;
      _initialized = true;
      if (UseAlternateScreen) _out.Write(AnsiCodes.SwitchToAlternate);
      _out.Write(AnsiCodes.HideCursor);
      _terminalCursorVisible = false;
      _out.Write(AnsiCodes.ClearAndHome);
    }

    /// <summary>
    /// Restore the cursor and original screen, then reset attributes. Repeated calls have no effect.
    /// </summary>
    public void Shutdown()
    {
      if (!_initialized || Testing) return;
      _initialized = false;
      if (_terminalCursorVisible != true)
        _out.Write(AnsiCodes.ShowCursor);
      _terminalCursorVisible = true;
      if (UseAlternateScreen) _out.Write(AnsiCodes.SwitchToMain);
      _out.Write(AnsiCodes.Reset);
      _initialized = false;
    }

    /// <summary>Returns the writable next-frame buffer for callers to draw into.</summary>
    public CellBuffer GetFrameBuffer() => _next;

    /// <summary>
    /// Select the cursor position to emit after drawing the frame.
    /// </summary>
    /// <param name="x">Zero-based terminal column.</param>
    /// <param name="y">Zero-based terminal row.</param>
    /// <param name="visible">Whether to position the cursor on the next frame.</param>
    public void SetCursorPosition(int x, int y, bool visible = true)
        => _cursor = (x, y, visible);

    /// <summary>
    /// Resize both buffers, retaining the cells that fit in the new dimensions.
    /// </summary>
    /// <param name="width">Positive number of terminal columns.</param>
    /// <param name="height">Positive number of terminal rows.</param>
    /// <exception cref="ArgumentOutOfRangeException">The dimensions are nonpositive or exceed array limits.</exception>
    public void Resize(int width, int height)
    {
      if (Width == width && Height == height) return;
      _current.Resize(width, height);
      _next.Resize(width, height);
      Width = width;
      Height = height;
      Resized?.Invoke(this, (width, height));
    }

    /// <summary>
    /// Render the next frame to the terminal, emitting only diff cells.
    /// Call <see cref="GetFrameBuffer"/> to draw into the next frame first.
    /// </summary>
    public void Render()
    {
      if (Testing) return;

      var sb = _output.Clear();
      bool? cursorVisibleAfterRender = _terminalCursorVisible;

      Rgba? lastFg = null;
      Rgba? lastBg = null;
      TextAttributes? lastAttrs = null; // null forces emit on first dirty cell

      for (int y = 0; y < Height; y++)
      {
        for (int x = 0; x < Width; x++)
        {
          var next = _next.GetCell(x, y) ?? Cell.Empty(BackgroundColor);
          var curr = _current.GetCell(x, y) ?? Cell.Empty(BackgroundColor);

          if (next.Codepoint == curr.Codepoint &&
              next.Grapheme == curr.Grapheme &&
              next.Fg == curr.Fg &&
              next.Bg == curr.Bg &&
              next.Attributes == curr.Attributes)
            continue;

          AnsiCodes.AppendMoveTo(sb, x + 1, y + 1);

          if (lastAttrs == null || next.Attributes != lastAttrs.Value)
          {
            sb.Append(AnsiCodes.Reset);
            AnsiCodes.AppendAttributes(sb, next.Attributes);
            lastFg = null; lastBg = null;
            lastAttrs = next.Attributes;
          }

          if (lastFg == null || next.Fg != lastFg.Value)
          {
            AnsiCodes.AppendFgColor(sb, next.Fg);
            lastFg = next.Fg;
          }

          if (lastBg == null || next.Bg != lastBg.Value)
          {
            AnsiCodes.AppendBgColor(sb, next.Bg);
            lastBg = next.Bg;
          }

          next.AppendTo(sb);
        }
      }

      // Position the cursor
      if (_cursor.Visible && Width > 0 && Height > 0)
      {
        if (cursorVisibleAfterRender != true)
        {
          sb.Append(AnsiCodes.ShowCursor);
          cursorVisibleAfterRender = true;
        }

        int cursorX = Math.Clamp(_cursor.X, 0, Width - 1);
        int cursorY = Math.Clamp(_cursor.Y, 0, Height - 1);
        AnsiCodes.AppendMoveTo(sb, cursorX + 1, cursorY + 1);
      }
      else
      {
        if (cursorVisibleAfterRender != false)
        {
          sb.Append(AnsiCodes.HideCursor);
          cursorVisibleAfterRender = false;
        }
      }

      _out.Write(sb);
      _out.Flush();
      // A failed write must leave the changes pending for the next render.
      _next.CopyFrameTo(_current);
      _terminalCursorVisible = cursorVisibleAfterRender;
    }

    /// <summary>
    /// End the terminal session and release both buffers. The writer stays open.
    /// </summary>
    public void Dispose()
    {
      if (_disposed) return;
      _disposed = true;
      Shutdown();
      _current.Dispose();
      _next.Dispose();
    }
  }
}
