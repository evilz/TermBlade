using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace TermBlade.Razor.Hosting;

internal sealed class TermBladeComponentActivator(IServiceProvider services) : IComponentActivator
{
  /// <summary>
  /// Creates the requested Razor component using the host services.
  /// </summary>
  /// <param name="componentType">Concrete Razor component to instantiate.</param>
  public IComponent CreateInstance(Type componentType)
      => (IComponent)ActivatorUtilities.CreateInstance(services, componentType);
}
