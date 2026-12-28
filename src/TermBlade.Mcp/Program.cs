using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TermBlade.Mcp;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
  DisableDefaults = true
});
builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
builder.Services.AddMcpServer()
    .WithStdioServerTransport()
    .WithTools<ComponentTools>();

await builder.Build().RunAsync();
