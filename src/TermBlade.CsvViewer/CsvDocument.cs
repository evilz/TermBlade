namespace TermBlade.CsvViewer;

/// <summary>
/// Holds parsed rows, column headers and the detected or supplied separator.
/// </summary>
public sealed class CsvDocument
{
  private readonly IReadOnlyList<IReadOnlyList<string>> _dataRows;

  private CsvDocument(IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> dataRows, char delimiter)
  {
    Headers = headers;
    _dataRows = dataRows;
    Delimiter = delimiter;
    ColumnCount = Math.Max(headers.Count, dataRows.Count == 0 ? 0 : dataRows.Max(row => row.Count));
  }

  /// <summary>Column names for the parsed table.</summary>
  public IReadOnlyList<string> Headers { get; }

  /// <summary>Data records in input order.</summary>
  public IReadOnlyList<IReadOnlyList<string>> Rows => _dataRows;

  /// <summary>Character separating fields in a record.</summary>
  public char Delimiter { get; }

  /// <summary>Maximum field count across the headers and all data rows.</summary>
  public int ColumnCount { get; }

  /// <summary>Loads and parses a CSV document from a file path.</summary>
  /// <param name="path">The CSV file path.</param>
  /// <param name="delimiter">Optional explicit delimiter. When omitted, the delimiter is detected from the first non-empty line.</param>
  /// <param name="hasHeader">Whether the first row contains column names.</param>
  /// <returns>The parsed CSV document.</returns>
  public static async Task<CsvDocument> LoadAsync(string path, char? delimiter, bool hasHeader)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(path);

    var content = await File.ReadAllTextAsync(path).ConfigureAwait(false);
    return Parse(content, delimiter, hasHeader);
  }

  /// <summary>Parses delimited text into a CSV document.</summary>
  /// <param name="content">The delimited text content.</param>
  /// <param name="delimiter">Optional explicit delimiter. When omitted, a delimiter is detected.</param>
  /// <param name="hasHeader">Whether the first row contains column names.</param>
  /// <returns>The parsed CSV document.</returns>
  public static CsvDocument Parse(string content, char? delimiter = null, bool hasHeader = true)
  {
    ArgumentNullException.ThrowIfNull(content);

    if (content.Length > 0 && content[0] == '\uFEFF')
    {
      content = content[1..];
    }

    var actualDelimiter = delimiter ?? DetectDelimiter(content);
    var rows = CsvParser.Parse(content, actualDelimiter);
    var headers = hasHeader && rows.Count > 0
        ? rows[0]
        : CreateDefaultHeaders(rows.Count == 0 ? 0 : rows.Max(row => row.Count));
    var dataRows = hasHeader && rows.Count > 0 ? rows.Skip(1).ToArray() : rows;

    return new CsvDocument(headers, dataRows, actualDelimiter);
  }

  private static IReadOnlyList<string> CreateDefaultHeaders(int count)
  {
    var headers = new string[count];
    for (var i = 0; i < count; i++)
    {
      headers[i] = $"Column {i + 1}";
    }

    return headers;
  }

  private static char DetectDelimiter(string content)
  {
    var candidates = new[] { ',', ';', '\t', '|' };
    var counts = new int[candidates.Length];
    var inQuotes = false;
    var fieldStart = true;
    var hasContent = false;

    for (var i = 0; i < content.Length; i++)
    {
      var current = content[i];
      if (current == '"')
      {
        hasContent = true;
        if (inQuotes && i + 1 < content.Length && content[i + 1] == '"')
        {
          i++;
        }
        else if (inQuotes)
        {
          inQuotes = false;
          fieldStart = false;
        }
        else if (fieldStart)
        {
          inQuotes = true;
        }
        else
        {
          fieldStart = false;
        }

        continue;
      }

      if (inQuotes)
      {
        continue;
      }

      if (current == '\r' || current == '\n')
      {
        if (hasContent)
        {
          break;
        }

        if (current == '\r' && i + 1 < content.Length && content[i + 1] == '\n')
        {
          i++;
        }

        fieldStart = true;
        continue;
      }

      hasContent = true;
      var candidateIndex = Array.IndexOf(candidates, current);
      if (candidateIndex >= 0)
      {
        counts[candidateIndex]++;
        fieldStart = true;
      }
      else
      {
        fieldStart = false;
      }
    }

    var bestIndex = 0;
    for (var i = 1; i < counts.Length; i++)
    {
      if (counts[i] > counts[bestIndex])
      {
        bestIndex = i;
      }
    }

    return candidates[bestIndex];
  }
}
