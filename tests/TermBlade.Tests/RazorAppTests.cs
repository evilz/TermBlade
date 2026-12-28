using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using TermBlade.Core.Layout;
using TermBlade.Core.Rendering;
using TermBlade.Razor.Hosting;
using TermBlade.Razor.Samples.Components;

namespace TermBlade.Tests;

public class RazorAppTests
{
  [Fact]
  public async Task FileManagerMountsInsideNestedBoxesWithTheCorrectPanelState()
  {
    var frame = await MountAsync<FileManager.FileManagerApp>(services =>
        services.AddSingleton<FileManager.IFileSystemOperations, FileManager.SystemFileSystemOperations>());
    Assert.Contains("Processes", frame);
    Assert.Contains("Metadata", frame);
    Assert.Contains("Clipboard", frame);
    Assert.Contains("Browser", frame);
  }

  [Fact]
  public async Task BothChessAppsMountWithClocksAndOnlyTheToolAdvertisesItsBot()
  {
    var sample = await MountAsync<ChessSample>();
    var tool = await MountAsync<Chess.ChessApp>();
    foreach (var frame in new[] { sample, tool })
    {
      Assert.Contains("White:", frame);
      Assert.Contains("Black:", frame);
      Assert.Contains("History", frame);
    }
    Assert.Contains("toggle bot", tool);
    Assert.DoesNotContain("toggle bot", sample);
  }

  [Fact]
  public async Task ApiExplorerListsHttpMethodsAndShowsParametersAndResponses()
  {
    var api = await ExplorerData.LoadAsync("openapi", null, CancellationToken.None);
    Assert.Equal(["GET", "POST", "GET"], api.Items.Select(item => item.Group));
    Assert.Contains("path id", api.Items.Last().Detail);
    Assert.Contains("404", api.Items.Last().Detail);
    var screen = await MountAsync<ExplorerSample>(services => services.AddSingleton(api));
    Assert.Contains("GET /books", screen);
    Assert.Contains("List available books", screen);
    Assert.Throws<InvalidDataException>(() => ExplorerData.Api("{}"));
  }

  [Fact]
  public async Task GitHubExplorerShowsOpenIssuesAndPullRequestsWithoutRunningTheirContents()
  {
    var data = ExplorerData.GitHub("owner/project", """
        [
          {"number":1,"title":"Bug","labels":[{"name":"ui"}],"user":{"login":"dev"},"body":"Details"},
          {"number":2,"title":"Patch","labels":[],"user":{"login":"dev"},"pull_request":{}}
        ]
        """);
    var screen = await MountAsync<ExplorerSample>(services => services.AddSingleton(data));
    Assert.Contains("Issue #1 Bug", screen);
    Assert.Contains("PR #2 Patch", screen);
    Assert.Contains("@dev · ui", screen);
    await Assert.ThrowsAsync<InvalidDataException>(() => ExplorerData.LoadAsync("github", "--help", CancellationToken.None));
  }

  private static async Task<string> MountAsync<T>(Action<IServiceCollection>? configure = null)
      where T : IComponent
  {
    var services = new ServiceCollection();
    services.AddLogging();
    services.AddTermBladeRazor();
    services.Configure<TermBladeRazorOptions>(options =>
    {
      options.Testing = true;
      options.TestingWidth = 128;
      options.TestingHeight = 50;
    });
    configure?.Invoke(services);
    await using var provider = services.BuildServiceProvider();
    var root = provider.GetRequiredService<TermBladeAppContext>().Renderer.Root;
    var renderer = provider.GetRequiredService<NoopComponentRenderer>();
    await renderer.MountComponentAsync<T>();
    return await renderer.Dispatcher.InvokeAsync(() =>
    {
      FlexLayout.Calculate(root.LayoutNode, 128, 50);
      var buffer = new RenderBuffer(128, 50);
      root.Render(buffer, 0);
      var frame = new System.Text.StringBuilder();
      for (int y = 0; y < 50; y++)
        for (int x = 0; x < 128; x++)
          buffer.GetCell(x, y)!.Value.AppendTo(frame);
      return frame.ToString();
    });
  }
}
