using System;
using System.Collections.Generic;
using TermBlade.Core.Ansi;

namespace TermBlade.Core.Text
{
  /// <summary>Logical cursor position inside an <see cref="EditBuffer"/>.</summary>
  public sealed class LogicalCursor
  {
    /// <summary>
    /// Gets or sets the row.
    /// </summary>
    public int Row { get; set; }
    /// <summary>
    /// Gets or sets the col.
    /// </summary>
    public int Col { get; set; }
    /// <summary>
    /// Gets or sets the offset.
    /// </summary>
    public int Offset { get; set; }

    /// <summary>
    /// Logical cursor.
    /// </summary>
    public LogicalCursor() { }
    /// <summary>
    /// Logical cursor.
    /// </summary>
    /// <param name="row">The row value.</param>
    /// <param name="col">The col value.</param>
    /// <param name="offset">The offset value.</param>
    public LogicalCursor(int row, int col, int offset) { Row = row; Col = col; Offset = offset; }

    /// <summary>
    /// Gets the clone.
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
    /// Gets the id.
    /// </summary>
    public int Id { get; } = System.Threading.Interlocked.Increment(ref _idSeq);

    private Rope _rope;
    internal Rope Document => _rope;
    private LogicalCursor _cursor = new();
    private bool _disposed;

    private readonly Stack<(Rope Rope, LogicalCursor Cursor)> _undoStack = new();
    private readonly Stack<(Rope Rope, LogicalCursor Cursor)> _redoStack = new();

    /// <summary>
    /// Gets or sets the default fg.
    /// </summary>
    public Rgba? DefaultFg { get; set; }
    /// <summary>
    /// Gets or sets the default bg.
    /// </summary>
    public Rgba? DefaultBg { get; set; }
    /// <summary>
    /// Gets or sets the default attributes.
    /// </summary>
    public TextAttributes? DefaultAttributes { get; set; }

    /// <summary>Fired after every mutation with the new full text.</summary>
    public event EventHandler<string>? TextChanged;

    /// <summary>
    /// Edit buffer.
    /// </summary>
    public EditBuffer() { _rope = new Rope(""); }

    /// <summary>
    /// Gets the create.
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
    /// Can undo.
    /// </summary>
    public bool CanUndo() { Guard(); return _undoStack.Count > 0; }
    /// <summary>
    /// Can redo.
    /// </summary>
    public bool CanRedo() { Guard(); return _redoStack.Count > 0; }
    /// <summary>
    /// Clear history.
    /// </summary>
    public void ClearHistory() { Guard(); _undoStack.Clear(); _redoStack.Clear(); }

    /// <summary>
    /// Undo.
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
    /// Redo.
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
    /// Set text.
    /// </summary>
    /// <param name="text">The text value.</param>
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
    /// Get text.
    /// </summary>
    public string GetText() { Guard(); return _rope.GetText(); }

    /// <summary>
    /// Get line count.
    /// </summary>
    public int GetLineCount()
    {
      Guard();
      return _rope.LineCount;
    }

    /// <summary>
    /// Get text range.
    /// </summary>
    /// <param name="startOffset">The startOffset value.</param>
    /// <param name="endOffset">The endOffset value.</param>
    public string GetTextRange(int startOffset, int endOffset)
    {
      Guard();
      return _rope.GetRange(startOffset, endOffset);
    }

    /// <summary>
    /// Get text range by coords.
    /// </summary>
    /// <param name="startRow">The startRow value.</param>
    /// <param name="startCol">The startCol value.</param>
    /// <param name="endRow">The endRow value.</param>
    /// <param name="endCol">The endCol value.</param>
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
    /// <param name="row">The row value.</param>
    /// <param name="col">The col value.</param>
    public int PositionToOffset(int row, int col)
    {
      Guard();
      if (row >= _rope.LineCount) return _rope.LineStart(_rope.LineCount - 1);
      row = Math.Max(0, row);
      int start = _rope.LineStart(row);
      return start + Math.Clamp(col, 0, _rope.LineEnd(row) - start);
    }

    /// <summary>
    /// Offset to position.
    /// </summary>
    /// <param name="offset">The offset value.</param>
    public LogicalCursor? OffsetToPosition(int offset)
    {
      Guard();
      if (offset < 0 || offset > _rope.Length) return null;
      int row = _rope.RowAt(offset);
      return new LogicalCursor(row, offset - _rope.LineStart(row), offset);
    }

    /// <summary>
    /// Get line start offset.
    /// </summary>
    /// <param name="row">The row value.</param>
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
    /// Get cursor position.
    /// </summary>
    public LogicalCursor GetCursorPosition() { Guard(); return _cursor; }

    /// <summary>
    /// Set cursor.
    /// </summary>
    /// <param name="row">The row value.</param>
    /// <param name="col">The col value.</param>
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
    /// <param name="offset">The offset value.</param>
    public void SetCursorByOffset(int offset)
    {
      Guard();
      _cursor.Offset = Math.Clamp(offset, 0, _rope.Length);
      SyncRowCol();
    }

    /// <summary>
    /// Move cursor left.
    /// </summary>
    public void MoveCursorLeft()
    {
      Guard();
      if (_cursor.Offset == 0) return;
      _cursor.Offset--;
      SyncRowCol();
    }

    /// <summary>
    /// Move cursor right.
    /// </summary>
    public void MoveCursorRight()
    {
      Guard();
      if (_cursor.Offset >= _rope.Length) return;
      _cursor.Offset = NextBoundary(_cursor.Offset);
      SyncRowCol();
    }

    /// <summary>
    /// Move cursor up.
    /// </summary>
    public void MoveCursorUp()
    {
      Guard();
      if (_cursor.Row > 0) SetCursor(_cursor.Row - 1, _cursor.Col);
    }

    /// <summary>
    /// Move cursor down.
    /// </summary>
    public void MoveCursorDown()
    {
      Guard();
      if (_cursor.Row + 1 < _rope.LineCount) SetCursor(_cursor.Row + 1, _cursor.Col);
    }

    /// <summary>
    /// Goto line.
    /// </summary>
    public void GotoLine(int line) { Guard(); SetCursor(line, 0); }

    /// <summary>
    /// Get eol.
    /// </summary>
    public LogicalCursor GetEol()
    {
      Guard();
      int end = _rope.LineEnd(_cursor.Row);
      return new LogicalCursor(_cursor.Row, end - _rope.LineStart(_cursor.Row), end);
    }

    /// <summary>
    /// Get next word boundary.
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
    /// Get prev word boundary.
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
    /// Insert char.
    /// </summary>
    /// <param name="ch">The ch value.</param>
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
    /// Insert text.
    /// </summary>
    /// <param name="text">The text value.</param>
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
    /// Delete char.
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
    /// Delete char backward.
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
    /// <param name="startLine">The startLine value.</param>
    /// <param name="startCol">The startCol value.</param>
    /// <param name="endLine">The endLine value.</param>
    /// <param name="endCol">The endCol value.</param>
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
    /// Gets the new line.
    /// </summary>
    public void NewLine() => InsertChar("\n");

    /// <summary>
    /// Delete line.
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
    /// Clear.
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
    /// Dispose.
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
