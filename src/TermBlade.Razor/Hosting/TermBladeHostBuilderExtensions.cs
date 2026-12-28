using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace TermBlade.Razor.Hosting;

/// <summary>
/// Represents term blade host builder extensions.
/// </summary>
public static class TermBladeHostBuilderExtensions
{
  extension(IHostBuilder hostBuilder)
  {
    /// <summary>
    /// Registers the terminal services and starts the root component with this host.
    /// </summary>
    /// <typeparam name="TComponent">Root Razor component mounted into the terminal.</typeparam>
    public IHostBuilder UseTermBladeRazor<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TComponent>()
        where TComponent : IComponent
    {
      hostBuilder.ConfigureServices(services =>
      {
        services.AddTermBladeRazor();
        services.AddHostedService<TermBladeHostedService<TComponent>>();
      });

      return hostBuilder;
    }
  }
}
