using System;
using System.Collections.Generic;
using TermBlade.Core.Ansi;

namespace TermBlade.Core.Syntax
{
  /// <summary>A single named style entry in a <see cref="SyntaxStyle"/>.</summary>
  public sealed class StyleDefinition
  {
    /// <summary>
    /// Identifier used to look up this entry.
    /// </summary>
    public string Name { get; set; } = "";
    /// <summary>
    /// Foreground color used to draw the glyphs.
    /// </summary>
    public Rgba? Fg { get; set; }
    /// <summary>
    /// Background color behind the glyphs.
    /// </summary>
    public Rgba? Bg { get; set; }
    /// <summary>
    /// Terminal style flags applied to the text.
    /// </summary>
    public TextAttributes Attributes { get; set; }
    /// <summary>
    /// Ordering weight used to resolve overlapping styles.
    /// </summary>
    public int Priority { get; set; }
  }

  /// <summary>
  /// Registry of named syntax styles. C# port of the Zig/TS <c>SyntaxStyle</c>.
  /// </summary>
  public sealed class SyntaxStyle
  {
    private readonly Dictionary<string, StyleDefinition> _styles =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Creates a registry of named syntax highlighting rules.
    /// </summary>
    public static SyntaxStyle Create() => new SyntaxStyle();

    /// <summary>
    /// Associates a style definition with its lookup name.
    /// </summary>
    /// <param name="definition">Named style and its rendering attributes.</param>
    public void RegisterStyle(StyleDefinition definition)
        => _styles[definition.Name] = definition;

    /// <summary>
    /// Looks up a syntax style by name.
    /// </summary>
    /// <param name="name">Registered name used for lookup.</param>
    public StyleDefinition? GetStyle(string name)
        => _styles.TryGetValue(name, out var s) ? s : null;

    /// <summary>
    /// Enumerates the registered syntax styles.
    /// </summary>
    public IEnumerable<StyleDefinition> AllStyles => _styles.Values;

    /// <summary>
    /// Merge two style definitions: override wins on non-null fields,
    /// attributes are OR-ed, priority takes the maximum.
    /// </summary>
    public static StyleDefinition MergeStyles(StyleDefinition baseStyle,
                                              StyleDefinition overrideStyle) =>
        new StyleDefinition
        {
          Name = overrideStyle.Name,
          Fg = overrideStyle.Fg ?? baseStyle.Fg,
          Bg = overrideStyle.Bg ?? baseStyle.Bg,
          Attributes = overrideStyle.Attributes | baseStyle.Attributes,
          Priority = Math.Max(baseStyle.Priority, overrideStyle.Priority),
        };
  }
}
