using System.Text;
using TermBlade.Core.Input;
using TermBlade.Core.Renderables;
using TermBlade.Core.Rendering;
using TermBlade.Core.Text;

namespace TermBlade.Tests;

public class EditingTests
{
  [Theory]
  [InlineData("😀")]
  [InlineData("e\u0301")]
  [InlineData("👩‍💻")]
  [InlineData("🇫🇷")]
  public void ParserAndEditorsKeepGraphemesTogether(string cluster)
  {
    var input = new InputRenderable(null);
    var textarea = new TextareaRenderable(null);
    var parser = new StdinParser();
    foreach (byte value in Encoding.UTF8.GetBytes(cluster))
    {
      foreach (var key in parser.Feed([value]).Cast<KeyEvent>())
      {
        if (key.Key.Length > 1) Assert.Null(key.Char);
        input.HandleKey(key);
        textarea.HandleKey(key);
      }
    }
    Assert.Equal(cluster, input.Value);
    Assert.Equal(cluster, textarea.Value);
    foreach (var editor in new Renderable[] { input, textarea })
    {
      editor.HandleKey(new() { Name = "left" });
      editor.LayoutNode.ComputedWidth = 6;
      editor.LayoutNode.ComputedHeight = 1;
      editor.Focus();
      var buffer = new RenderBuffer(6, 1);
      editor.Render(buffer, 0);
      var first = buffer.GetCell(0, 0)!.Value;
      Assert.Equal(cluster, first.Grapheme ?? char.ConvertFromUtf32(first.Codepoint));
      editor.HandleKey(new() { Name = "delete" });
    }
    Assert.Empty(input.Value);
    Assert.Empty(textarea.Value);
    textarea.HandleKey(new() { Name = "ctrl+z" });
    Assert.Equal(cluster, textarea.Value);
    textarea.HandleKey(new() { Name = "ctrl+y" });
    Assert.Empty(textarea.Value);

    using var edit = new EditBuffer();
    edit.SetText("A" + cluster + "B");
    edit.SetCursorByOffset(2);
    Assert.Equal(1, edit.GetCursorPosition().Offset);
    edit.MoveCursorRight();
    Assert.Equal(1 + cluster.Length, edit.GetCursorPosition().Offset);
    edit.DeleteCharBackward();
    Assert.Equal("AB", edit.GetText());
    edit.Undo();
    edit.DeleteRange(0, 2, 0, 3);
    Assert.Equal("AB", edit.GetText());
  }

  [Theory]
  [InlineData("\u001b[1;5C", 3)]
  [InlineData("\u001b[1;5C\u001b[1;5C", 8)]
  [InlineData("\u001b[1;5C\u001b[1;5C\u001b[1;5D", 4)]
  public void StreamingModifiedArrowsMoveByWord(string input, int offset)
  {
    var editor = new TextareaRenderable(null, new() { InitialValue = "a😀 beta" });
    var parser = new StdinParser();
    foreach (var b in Encoding.UTF8.GetBytes(input))
      foreach (var key in parser.Feed([b]).Cast<KeyEvent>())
        editor.HandleKey(key);
    Assert.Equal(offset, editor.LogicalCursor.Offset);
    Assert.Equal("a😀 beta", editor.Value);
  }

  [Fact]
  public void WindowsSurrogatePairAndLengthLimitsAreAtomic()
  {
    using var renderer = new CliRenderer(new() { Testing = true });
    Assert.Null(renderer.DecodeWindowsKey(new('\ud83d', 0, false, false, false)));
    var key = renderer.DecodeWindowsKey(new('\ude00', 0, false, false, false));
    Assert.NotNull(key);
    Assert.Null(key.Char);
    Assert.Equal("😀", key.Key);
    var input = new InputRenderable(null, new() { MaxLength = 1, Value = "😀" });
    input.HandleKey(key);
    Assert.Empty(input.Value);
    input.MaxLength = 2;
    input.HandleKey(key);
    Assert.Equal("😀", input.Value);
    input.HandleKey(new() { Name = "backspace" });
    Assert.Empty(input.Value);
  }

  [Fact]
  public void MultilineLookupSurvivesEditsAtLeafBoundaries()
  {
    using var edit = new EditBuffer();
    edit.SetText(string.Concat(Enumerable.Repeat("1234567\n", 20000)));
    for (int i = 0; i < 20000; i += 29)
    {
      edit.SetCursor(i, 6);
      edit.MoveCursorDown();
      edit.MoveCursorUp();
      Assert.Equal(i * 8 + 6, edit.GetCursorPosition().Offset);
      Assert.Equal(i * 8 + 7, edit.GetEol().Offset);
    }
    edit.SetCursor(64, 0);
    edit.InsertText("界\n");
    Assert.Equal(20002, edit.GetLineCount());
    Assert.Equal(514, edit.GetLineStartOffset(65));
    edit.DeleteLine();
    Assert.Equal(20001, edit.GetLineCount());
    edit.Undo();
    edit.Undo();
    Assert.Equal(512, edit.GetLineStartOffset(64));
    Assert.Equal(160000, edit.PositionToOffset(20000, 1));
  }

  [Theory]
  [InlineData("abcdef", "abc", "def")]
  [InlineData("abc def", "abc", "def")]
  [InlineData("ab cd", "ab ", "cd ")]
  [InlineData("ab\ncd", "ab ", "cd ")]
  public void TextareaWrapsWordsAndReflowsAfterModeChanges(string value, string first, string second)
  {
    using var renderer = new CliRenderer(new() { Testing = true });
    var editor = new TextareaRenderable(renderer, new() { InitialValue = value, WrapMode = "word" });
    editor.LayoutNode.ComputedWidth = 3;
    editor.LayoutNode.ComputedHeight = 2;
    var buffer = new RenderBuffer(3, 2);
    editor.Render(buffer, 0);
    Assert.Equal(first, Row(0));
    Assert.Equal(second, Row(1));
    editor.WrapMode = "none";
    editor.Focus();
    editor.HandleKey(new() { Name = "end" });
    editor.Render(buffer, 0);
    Assert.Equal(value.Split('\n')[0][^2..] + " ", Row(0));
    string Row(int row) => new(Enumerable.Range(0, 3).Select(i => (char)buffer.GetCell(i, row)!.Value.Codepoint).ToArray());
  }
}
