namespace TermBlade.Core.Plugins
{
  /// <summary>
  /// Participates in registration and removal from a plugin registry.
  /// </summary>
  public interface IPlugin
  {
    /// <summary>Case-insensitive key used to look up this plugin.</summary>
    string Name { get; }
    /// <summary>Attaches the plugin to the registry and initializes its resources.</summary>
    void Register(PluginRegistry registry);
    /// <summary>Releases the resources held by this plugin before its registry entry is removed.</summary>
    void Unregister(PluginRegistry registry);
  }
}
