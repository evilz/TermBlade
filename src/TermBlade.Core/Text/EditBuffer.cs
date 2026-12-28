using System;
using System.Collections.Generic;
using TermBlade.Core.Ansi;

namespace TermBlade.Core.Text
{
  /// <summary>Logical cursor position inside an <see cref="EditBuffer"/>.</summary>
  public sealed class LogicalCursor
  {
    /// <summary>
    /// Zero-based line containing the cursor.
    /// </summary>
    public int Row { get; set; }
    /// <summary>
    /// Zero-based column within the current line.
    /// </summary>
    public int Col { get; set; }
    /// <summary>
    /// Absolute UTF-16 offset from the beginning of the text.
    /// </summary>
    public int Offset { get; set; }

    /// <summary>
    /// Creates an editor position from line, column and offset coordinates.
    /// </summary>
    public LogicalCursor() { }
    /// <summary>
    /// Creates an editor position from line, column and offset coordinates.
    /// </summary>
    /// <param name="row">Zero-based line index.</param>
    /// <param name="col">Zero-based column within the line.</param>
    /// <param name="offset">Absolute UTF-16 offset into the text.</param>
    public LogicalCursor(int row, int col, int offset) { Row = row; Col = col; Offset = offset; }

    /// <summary>
    /// Copies the position so later movements are independent.
    /// </summary>
    public LogicalCursor Clone() => new LogicalCursor(Row, Col, Offset);
  }

  /// <summary>
  /// Rope-backed text editor with cursor tracking, undo/redo, insert/delete,
  /// line operations, and range queries. C# port of the Zig/TS <c>EditBuffer</c>.
  /// </summary>
  public sealed class EditBuffer : IDisposable
  {
    private static int _idSeq;

    /// <summary>
    /// Identifier used to distinguish this instance from its peers.
    /// </summary>
    public int Id { get; } = System.Threading.Interlocked.Increment(ref _idSeq);

    private Rope _rope;
    internal Rope Document => _rope;
    private LogicalCursor _cursor = new();
    private bool _disposed;

    private readonly Stack<(Rope Rope, LogicalCursor Cursor)> _undoStack = new();
    private readonly Stack<(Rope Rope, LogicalCursor Cursor)> _redoStack = new();

    /// <summary>
    /// Foreground color used when a run omits its own color.
    /// </summary>
    public Rgba? DefaultFg { get; set; }
    /// <summary>
    /// Background color used when a run omits its own color.
    /// </summary>
    public Rgba? DefaultBg { get; set; }
    /// <summary>
    /// Style flags used for unstyled text.
    /// </summary>
    public TextAttributes? DefaultAttributes { get; set; }

    /// <summary>Fired after every mutation with the new full text.</summary>
    public event EventHandler<string>? TextChanged;

    /// <summary>
    /// Creates an editor with an independent undo history.
    /// </summary>
    public EditBuffer() { _rope = new Rope(""); }

    /// <summary>
    /// Creates an independent editor with its own cursor and undo history.
    /// </summary>
    public static EditBuffer Create() => new EditBuffer();

    // ── guard ─────────────────────────────────────────────────────────────────

    private void Guard()
    {
      if (_disposed) throw new ObjectDisposedException(nameof(EditBuffer));
    }

    // ── undo / redo ───────────────────────────────────────────────────────────

    private void SaveUndo()
    {
      _undoStack.Push((_rope, _cursor.Clone()));
      _redoStack.Clear();
    }

    /// <summary>
    /// Returns true when a previous edit can be restored.
    /// </summary>
    public bool CanUndo() { Guard(); return _undoStack.Count > 0; }
    /// <summary>
    /// Returns true when an undone edit can be reapplied.
    /// </summary>
    public bool CanRedo() { Guard(); return _redoStack.Count > 0; }
    /// <summary>
    /// Discards undo and redo snapshots without changing the text.
    /// </summary>
    public void ClearHistory() { Guard(); _undoStack.Clear(); _redoStack.Clear(); }

    /// <summary>
    /// Restores the previous text and cursor. Returns null when no edit is available.
    /// </summary>
    public string? Undo()
    {
      Guard();
      if (_undoStack.Count == 0) return null;
      _redoStack.Push((_rope, _cursor.Clone()));
      (_rope, _cursor) = _undoStack.Pop();
      TextChanged?.Invoke(this, _rope.GetText());
      return "undo";
    }

    /// <summary>
    /// Reapplies the last undone edit. Returns null when no edit is available.
    /// </summary>
    public string? Redo()
    {
      Guard();
      if (_redoStack.Count == 0) return null;
      _undoStack.Push((_rope, _cursor.Clone()));
      (_rope, _cursor) = _redoStack.Pop();
      TextChanged?.Invoke(this, _rope.GetText());
      return "redo";
    }

    // ── text access ───────────────────────────────────────────────────────────

    /// <summary>
    /// Replaces all text, moves the cursor to the start and resets both history stacks.
    /// </summary>
    /// <param name="text">Source text for the operation.</param>
    public void SetText(string text)
    {
      Guard();
      _rope = new Rope(text);
      _cursor = new LogicalCursor();
      _undoStack.Clear();
      _redoStack.Clear();
      TextChanged?.Invoke(this, text);
    }

    /// <summary>
    /// Returns the current contents as one string.
    /// </summary>
    public string GetText() { Guard(); return _rope.GetText(); }

    /// <summary>
    /// Counts logical lines, including a final empty line after a trailing newline.
    /// </summary>
    public int GetLineCount()
    {
      Guard();
      return _rope.LineCount;
    }

    /// <summary>
    /// Returns the text between two absolute UTF-16 offsets, excluding the end.
    /// </summary>
    /// <param name="startOffset">Inclusive start in UTF-16 code units.</param>
    /// <param name="endOffset">Exclusive end in UTF-16 code units.</param>
    public string GetTextRange(int startOffset, int endOffset)
    {
      Guard();
      return _rope.GetRange(startOffset, endOffset);
    }

    /// <summary>
    /// Reads a range using zero-based line and column coordinates.
    /// </summary>
    /// <param name="startRow">First line of the range.</param>
    /// <param name="startCol">Starting column on the first line.</param>
    /// <param name="endRow">Line containing the end of the range.</param>
    /// <param name="endCol">Ending column on the last line.</param>
    public string GetTextRangeByCoords(int startRow, int startCol, int endRow, int endCol)
    {
      Guard();
      int s = PositionToOffset(startRow, startCol);
      int e = PositionToOffset(endRow, endCol);
      return _rope.GetRange(s, e);
    }

    // ── position helpers ──────────────────────────────────────────────────────

    /// <summary>
    /// Converts a zero-based line and UTF-16 column to a document offset. Columns clamp to the line.
    /// </summary>
    /// <param name="row">Zero-based line index.</param>
    /// <param name="col">Zero-based column within the line.</param>
    public int PositionToOffset(int row, int col)
    {
      Guard();
      if (row >= _rope.LineCount) return _rope.LineStart(_rope.LineCount - 1);
      row = Math.Max(0, row);
      int start = _rope.LineStart(row);
      return start + Math.Clamp(col, 0, _rope.LineEnd(row) - start);
    }

    /// <summary>
    /// Converts an absolute offset into a logical row and column.
    /// </summary>
    /// <param name="offset">Absolute UTF-16 offset into the text.</param>
    public LogicalCursor? OffsetToPosition(int offset)
    {
      Guard();
      if (offset < 0 || offset > _rope.Length) return null;
      int row = _rope.RowAt(offset);
      return new LogicalCursor(row, offset - _rope.LineStart(row), offset);
    }

    /// <summary>
    /// Returns the absolute offset of the first character on the requested line.
    /// </summary>
    /// <param name="row">Zero-based line index.</param>
    public int GetLineStartOffset(int row)
    {
      Guard();
      return PositionToOffset(row, 0);
    }

    private void SyncRowCol()
    {
      int offset = FloorBoundary(Math.Clamp(_cursor.Offset, 0, _rope.Length));
      _cursor.Row = _rope.RowAt(offset);
      _cursor.Col = offset - _rope.LineStart(_cursor.Row);
      _cursor.Offset = offset;
    }

    private int FloorBoundary(int offset)
    {
      if (offset <= 0 || offset >= _rope.Length) return offset;
      if (char.IsAscii(_rope[offset - 1]) && char.IsAscii(_rope[offset])) return offset;
      int row = _rope.RowAt(offset);
      int start = _rope.LineStart(row);
      return start + TextElements.Floor(_rope.GetRange(start, _rope.LineEnd(row)), offset - start);
    }

    private int NextBoundary(int offset)
    {
      if (offset >= _rope.Length) return _rope.Length;
      if (_rope[offset] == '\n' || offset + 1 == _rope.Length ||
          (char.IsAscii(_rope[offset]) && char.IsAscii(_rope[offset + 1]))) return offset + 1;
      var suffix = _rope.GetRange(offset, _rope.LineEnd(_rope.RowAt(offset)));
      return offset + TextElements.Next(suffix, 0);
    }

    // ── cursor ────────────────────────────────────────────────────────────────

    /// <summary>
    /// Returns the current logical cursor in the underlying text.
    /// </summary>
    public LogicalCursor GetCursorPosition() { Guard(); return _cursor; }

    /// <summary>
    /// Moves the cursor to a zero-based line and column.
    /// </summary>
    /// <param name="row">Zero-based line index.</param>
    /// <param name="col">Zero-based column within the line.</param>
    public void SetCursor(int row, int col)
    {
      Guard();
      row = Math.Clamp(row, 0, _rope.LineCount - 1);
      int start = _rope.LineStart(row);
      int offset = FloorBoundary(start + Math.Clamp(col, 0, _rope.LineEnd(row) - start));
      _cursor = new LogicalCursor(row, offset - start, offset);
    }

    /// <summary>
    /// Moves to a UTF-16 offset, snapping left to the start of a grapheme cluster.
    /// </summary>
    /// <param name="offset">Absolute UTF-16 offset into the text.</param>
    public void SetCursorByOffset(int offset)
    {
      Guard();
      _cursor.Offset = Math.Clamp(offset, 0, _rope.Length);
      SyncRowCol();
    }

    /// <summary>
    /// Moves to the previous text boundary, crossing lines when needed.
    /// </summary>
    public void MoveCursorLeft()
    {
      Guard();
      if (_cursor.Offset == 0) return;
      _cursor.Offset--;
      SyncRowCol();
    }

    /// <summary>
    /// Moves to the next text boundary, crossing lines when needed.
    /// </summary>
    public void MoveCursorRight()
    {
      Guard();
      if (_cursor.Offset >= _rope.Length) return;
      _cursor.Offset = NextBoundary(_cursor.Offset);
      SyncRowCol();
    }

    /// <summary>
    /// Moves to the preceding line when one exists.
    /// </summary>
    public void MoveCursorUp()
    {
      Guard();
      if (_cursor.Row > 0) SetCursor(_cursor.Row - 1, _cursor.Col);
    }

    /// <summary>
    /// Moves to the following line when one exists.
    /// </summary>
    public void MoveCursorDown()
    {
      Guard();
      if (_cursor.Row + 1 < _rope.LineCount) SetCursor(_cursor.Row + 1, _cursor.Col);
    }

    /// <summary>
    /// Moves to the start of the requested zero-based line.
    /// </summary>
    public void GotoLine(int line) { Guard(); SetCursor(line, 0); }

    /// <summary>
    /// Returns the position at the end of the current line.
    /// </summary>
    public LogicalCursor GetEol()
    {
      Guard();
      int end = _rope.LineEnd(_cursor.Row);
      return new LogicalCursor(_cursor.Row, end - _rope.LineStart(_cursor.Row), end);
    }

    /// <summary>
    /// Finds the next word boundary without moving the cursor.
    /// </summary>
    public LogicalCursor GetNextWordBoundary()
    {
      Guard();
      var text = _rope;
      int offset = _cursor.Offset;
      while (offset < text.Length && char.IsWhiteSpace(text[offset])) offset++;
      while (offset < text.Length && !char.IsWhiteSpace(text[offset])) offset++;
      return OffsetToPosition(offset) ?? new LogicalCursor(0, 0, 0);
    }

    /// <summary>
    /// Finds the preceding word boundary without moving the cursor.
    /// </summary>
    public LogicalCursor GetPrevWordBoundary()
    {
      Guard();
      var text = _rope;
      int offset = _cursor.Offset;
      if (offset > 0) offset--;
      while (offset > 0 && char.IsWhiteSpace(text[offset])) offset--;
      while (offset > 0 && !char.IsWhiteSpace(text[offset - 1])) offset--;
      return OffsetToPosition(offset) ?? new LogicalCursor(0, 0, 0);
    }

    // ── mutations ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Inserts text at the cursor and advances past the inserted text.
    /// </summary>
    /// <param name="ch">Text to insert at the cursor.</param>
    public void InsertChar(string ch)
    {
      Guard();
      SaveUndo();
      _rope = _rope.Insert(_cursor.Offset, ch);
      _cursor.Offset += ch.Length;
      SyncRowCol();
      TextChanged?.Invoke(this, _rope.GetText());
    }

    /// <summary>
    /// Inserts a string at the current cursor position.
    /// </summary>
    /// <param name="text">Source text for the operation.</param>
    public void InsertText(string text)
    {
      Guard();
      SaveUndo();
      _rope = _rope.Insert(_cursor.Offset, text);
      _cursor.Offset += text.Length;
      SyncRowCol();
      TextChanged?.Invoke(this, _rope.GetText());
    }

    /// <summary>
    /// Deletes the text element under the cursor if present.
    /// </summary>
    public void DeleteChar()
    {
      Guard();
      if (_cursor.Offset >= _rope.Length) return;
      SaveUndo();
      _rope = _rope.Delete(_cursor.Offset, NextBoundary(_cursor.Offset));
      TextChanged?.Invoke(this, _rope.GetText());
    }

    /// <summary>
    /// Removes the preceding text element and moves the cursor back.
    /// </summary>
    public void DeleteCharBackward()
    {
      Guard();
      if (_cursor.Offset == 0) return;
      SaveUndo();
      int start = FloorBoundary(_cursor.Offset - 1);
      _rope = _rope.Delete(start, _cursor.Offset);
      _cursor.Offset = start;
      SyncRowCol();
      TextChanged?.Invoke(this, _rope.GetText());
    }

    /// <summary>
    /// Deletes a half-open range, expanding partial graphemes to their boundaries.
    /// </summary>
    /// <param name="startLine">First line of the range.</param>
    /// <param name="startCol">Starting column on the first line.</param>
    /// <param name="endLine">Line containing the end of the range.</param>
    /// <param name="endCol">Ending column on the last line.</param>
    public void DeleteRange(int startLine, int startCol, int endLine, int endCol)
    {
      Guard();
      int s = PositionToOffset(startLine, startCol);
      int e = PositionToOffset(endLine, endCol);
      if (s >= e) return;
      s = FloorBoundary(s);
      int last = FloorBoundary(e);
      if (last < e) e = NextBoundary(last);
      SaveUndo();
      _rope = _rope.Delete(s, e);
      if (_cursor.Offset > s)
        _cursor.Offset = Math.Max(s, _cursor.Offset - (e - s));
      SyncRowCol();
      TextChanged?.Invoke(this, _rope.GetText());
    }

    /// <summary>
    /// Inserts a line feed at the cursor.
    /// </summary>
    public void NewLine() => InsertChar("\n");

    /// <summary>
    /// Removes the current logical line.
    /// </summary>
    public void DeleteLine()
    {
      Guard();
      SaveUndo();
      int start = _rope.LineStart(_cursor.Row);
      int end = _rope.LineStart(_cursor.Row + 1);
      _rope = _rope.Delete(start, end);
      SyncRowCol();
      TextChanged?.Invoke(this, _rope.GetText());
    }

    /// <summary>
    /// Deletes all text as an undoable edit and returns the cursor to the start.
    /// </summary>
    public void Clear()
    {
      Guard();
      SaveUndo();
      _rope = new Rope("");
      _cursor = new LogicalCursor();
      TextChanged?.Invoke(this, "");
    }

    /// <summary>
    /// Releases this instance's resources. Repeated calls are safe.
    /// </summary>
    public void Dispose()
    {
      if (_disposed) return;
      _disposed = true;
      _undoStack.Clear();
      _redoStack.Clear();
      _rope = new Rope("");
      _cursor = new LogicalCursor();
      TextChanged = null;
    }
  }
}
