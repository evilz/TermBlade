using System;
using System.Collections.Generic;
using System.Linq;
using TermBlade.Core.Ansi;

namespace TermBlade.Core.Text
{
  /// <summary>
  /// Read-only styled text store — C# port of the TS/Zig <c>TextBuffer</c>.
  /// Holds a sequence of <see cref="StyledChunk"/>s and exposes plain-text queries.
  /// </summary>
  public sealed class TextBuffer : IDisposable
  {
    private readonly List<StyledChunk> _chunks = new();
    private bool _disposed;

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

    private string PlainText => string.Concat(_chunks.Select(c => c.Text));

    /// <summary>Number of non-newline characters.</summary>
    public int Length => PlainText.Replace("\n", "").Length;
    /// <summary>
    /// Size of the encoded text in bytes.
    /// </summary>
    public int ByteSize => System.Text.Encoding.UTF8.GetByteCount(PlainText);

    /// <summary>
    /// Allocates a text buffer with independent styles and content.
    /// </summary>
    public static TextBuffer Create() => new TextBuffer();

    /// <summary>
    /// Replaces the entire contents with plain text.
    /// </summary>
    /// <param name="text">Source text for the operation.</param>
    public void SetText(string text)
    {
      Guard();
      _chunks.Clear();
      _chunks.Add(new StyledChunk(text, DefaultFg, DefaultBg,
                                  DefaultAttributes ?? TextAttributes.None));
    }

    /// <summary>
    /// Replaces the contents while preserving the supplied text styles.
    /// </summary>
    /// <param name="text">Source text for the operation.</param>
    public void SetStyledText(StyledText text)
    {
      Guard();
      _chunks.Clear();
      _chunks.AddRange(text.Chunks);
    }

    /// <summary>
    /// Returns all text without style information.
    /// </summary>
    public string GetPlainText() { Guard(); return PlainText; }

    /// <summary>
    /// Returns the ordered runs that make up the buffer.
    /// </summary>
    public List<StyledChunk> GetChunks() { Guard(); return new List<StyledChunk>(_chunks); }

    /// <summary>
    /// Changes the fallback foreground used for unstyled runs.
    /// </summary>
    public void SetDefaultFg(Rgba? fg) { Guard(); DefaultFg = fg; }
    /// <summary>
    /// Changes the fallback background used for unstyled runs.
    /// </summary>
    public void SetDefaultBg(Rgba? bg) { Guard(); DefaultBg = bg; }
    /// <summary>
    /// Changes the fallback flags used for unstyled runs.
    /// </summary>
    public void SetDefaultAttributes(TextAttributes? a) { Guard(); DefaultAttributes = a; }

    private void Guard()
    {
      if (_disposed) throw new ObjectDisposedException(nameof(TextBuffer));
    }

    /// <summary>
    /// Releases this instance's resources. Repeated calls are safe.
    /// </summary>
    public void Dispose() { _disposed = true; }
  }
}
