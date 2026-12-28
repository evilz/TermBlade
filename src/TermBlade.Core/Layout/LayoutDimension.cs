using System.Globalization;

namespace TermBlade.Core.Layout;

/// <summary>
/// Specifies a fixed cell count, a percentage of the container or automatic sizing.
/// </summary>
public readonly struct LayoutDimension
{
  /// <summary>
  /// Unit used to resolve the requested size against its container.
  /// </summary>
  public enum DimType
  {
    /// <summary>A size in terminal cells.</summary>
    Fixed,
    /// <summary>Defer sizing to the parent layout.</summary>
    Auto,
    /// <summary>A percentage of the available space.</summary>
    Percent,
  }

  /// <summary>
  /// Selects fixed cells, percentage sizing or automatic resolution.
  /// </summary>
  public DimType Type { get; }
  /// <summary>
  /// Cell count or percentage before resolving the dimension.
  /// </summary>
  public float Value { get; }

  private LayoutDimension(DimType type, float value) { Type = type; Value = value; }

  /// <summary>
  /// Defers the size decision to the layout algorithm.
  /// </summary>
  public static LayoutDimension Auto => new(DimType.Auto, 0);
  /// <summary>
  /// Creates a dimension measured in terminal cells.
  /// </summary>
  /// <param name="v">Finite, nonnegative magnitude of the dimension.</param>
  /// <exception cref="ArgumentOutOfRangeException">The value is negative or not finite.</exception>
  public static LayoutDimension Fixed(float v)
  {
    ValidateValue(v, nameof(v));
    return new(DimType.Fixed, v);
  }
  /// <summary>
  /// Creates a relative dimension where 100 means the entire container.
  /// </summary>
  /// <param name="v">Finite, nonnegative magnitude of the dimension.</param>
  /// <exception cref="ArgumentOutOfRangeException">The value is negative or not finite.</exception>
  public static LayoutDimension Percent(float v)
  {
    ValidateValue(v, nameof(v));
    return new(DimType.Percent, v);
  }

  /// <summary>
  /// Parses a fixed or percentage dimension using invariant numeric syntax.
  /// </summary>
  /// <param name="value">Requested size or spacing.</param>
  /// <exception cref="FormatException">A string is not <c>auto</c> or a valid invariant number.</exception>
  /// <exception cref="ArgumentOutOfRangeException">A numeric value is negative or not finite.</exception>
  public static LayoutDimension Parse(object? value)
  {
    return value switch
    {
      null => Auto,
      int i => CreateParsedValue(i, DimType.Fixed),
      float f => CreateParsedValue(f, DimType.Fixed),
      double d => CreateParsedValue((float)d, DimType.Fixed),
      string s when s.Equals("auto", StringComparison.OrdinalIgnoreCase) => Auto,
      string s => ParseString(s),
      _ => Auto,
    };
  }

  private static LayoutDimension ParseString(string value)
  {
    var text = value.Trim();
    if (text.Equals("auto", StringComparison.OrdinalIgnoreCase))
      return Auto;

    bool isPercent = text.EndsWith('%');
    var number = isPercent ? text[..^1].Trim() : text;
    if (!float.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
      throw new FormatException($"'{value}' is not a valid layout dimension.");

    return CreateParsedValue(parsed, isPercent ? DimType.Percent : DimType.Fixed);
  }

  private static LayoutDimension CreateParsedValue(float value, DimType type)
  {
    ValidateValue(value, nameof(value));
    return new(type, value);
  }

  private static void ValidateValue(float value, string paramName)
  {
    if (!float.IsFinite(value) || value < 0)
      throw new ArgumentOutOfRangeException(paramName, value, "Layout dimensions must be finite and non-negative.");
  }

  /// <summary>
  /// Returns a cell count relative to the given container. Auto returns the container size.
  /// </summary>
  /// <param name="containerSize">Available space in terminal cells.</param>
  public float Resolve(float containerSize)
  {
    return Type switch
    {
      DimType.Fixed => Value,
      DimType.Percent => containerSize * Value / 100f,
      _ => containerSize,
    };
  }
}
