using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using TermBlade.Gallery.Components;
using TermBlade.Mcp;

namespace TermBlade.Tests;

public class McpTests
{
  [Fact]
  public async Task StdioServerExposesTheGalleryWithoutAWorkingDirectoryDependency()
  {
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
    var transport = new StdioClientTransport(new()
    {
      Command = "dotnet",
      Arguments = [typeof(ComponentTools).Assembly.Location],
      WorkingDirectory = Path.GetTempPath()
    });
    await using var client = await McpClient.CreateAsync(transport, cancellationToken: timeout.Token);
    var tools = await client.ListToolsAsync(cancellationToken: timeout.Token);
    Assert.Equal(["get_component", "search_components"], tools.Select(tool => tool.Name).Order());

    var catalog = await client.CallToolAsync("search_components", cancellationToken: timeout.Token);
    Assert.Contains("Table —", Assert.IsType<TextContentBlock>(Assert.Single(catalog.Content)).Text);

    var table = await client.CallToolAsync("get_component",
        new Dictionary<string, object?> { ["name"] = "Table" }, cancellationToken: timeout.Token);
    Assert.Contains("TableDemo.razor", Assert.IsType<TextContentBlock>(Assert.Single(table.Content)).Text);
  }

  [Fact]
  public void CatalogUsesActualParametersAndEachDemosOwnSource()
  {
    var root = new DirectoryInfo(AppContext.BaseDirectory);
    while (!File.Exists(Path.Combine(root.FullName, "TermBlade.slnx"))) root = root.Parent!;
    Assert.Equal(ComponentTools.Search(""), ComponentTools.Search(null));
    foreach (var entry in GalleryCatalog.Entries)
    {
      var result = ComponentTools.Get(entry.Name);
      Assert.Contains("TermBlade.Razor.Components." + entry.Name, result);
      Assert.Contains(entry.RazorCode, result);
      Assert.Equal(File.ReadAllText(Path.Combine(root.FullName, "samples", "TermBlade.Gallery", entry.SourceFile)), entry.RazorCode);
    }
    var table = ComponentTools.Get(" table ");
    Assert.Contains("Rows: IReadOnlyList<IReadOnlyList<String>>", table);
    Assert.Contains("Width:", table);
    Assert.Contains("Table —", ComponentTools.Search("TABLE"));
    Assert.StartsWith("No matches", ComponentTools.Search("nonexistent"));
    Assert.Throws<McpException>(() => ComponentTools.Get("../README.md"));
  }
}
