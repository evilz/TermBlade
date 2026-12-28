using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace TermBlade.Razor.Hosting;

/// <summary>
/// Registers the services used to render Razor components in a terminal.
/// </summary>
public static class TermBladeRazorServiceCollectionExtensions
{
  extension(IServiceProvider services)
  {
    /// <summary>
    /// Checks whether terminal rendering services are already registered.
    /// </summary>
    public bool HasTermBladeRazorServices =>
        services.GetService<IServiceProviderIsService>() is { } serviceChecker &&
        serviceChecker.IsService(typeof(TermBladeAppContext)) &&
        serviceChecker.IsService(typeof(NoopComponentRenderer));
  }

  extension(IServiceCollection services)
  {
    /// <summary>
    /// Registers the services required by the terminal component renderer.
    /// </summary>
    /// <returns>The original collection with terminal services registered.</returns>
    public IServiceCollection AddTermBladeRazor()
    {
      services.AddOptions<TermBladeRazorOptions>();
      services.TryAddSingleton<IComponentActivator, TermBladeComponentActivator>();
      services.TryAddSingleton<TermBladeAppContext>();
      services.TryAddSingleton<NoopComponentRenderer>();
      return services;
    }
  }
}
