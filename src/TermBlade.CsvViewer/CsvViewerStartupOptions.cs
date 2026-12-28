namespace TermBlade.CsvViewer;

internal sealed class CsvViewerStartupOptions
{
  /// <summary>
  /// Location of the delimited file opened on startup.
  /// </summary>
  public string FilePath { get; set; } = string.Empty;

  /// <summary>
  /// Character separating fields in a record.
  /// </summary>
  public char? Delimiter { get; set; }

  /// <summary>
  /// Treat the first record as column names.
  /// </summary>
  public bool HasHeader { get; set; } = true;
}
