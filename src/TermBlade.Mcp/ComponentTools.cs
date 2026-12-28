using System.ComponentModel;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using TermBlade.Gallery.Components;

namespace TermBlade.Mcp;

[McpServerToolType]
internal sealed class ComponentTools
{
  private ComponentTools() { }

  [McpServerTool(Name = "search_components", ReadOnly = true, OpenWorld = false)]
  [Description("Find TermBlade Razor components by name or words in their English descriptions. Omit query for the complete catalog.")]
  public static string Search([Description("For example, table or keyboard.")] string? query = null)
  {
    var words = (query ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
    var matches = GalleryCatalog.Entries
        .Where(entry => words.All(word => entry.Name.Contains(word, StringComparison.OrdinalIgnoreCase)
            || entry.Description.Contains(word, StringComparison.OrdinalIgnoreCase)))
        .OrderBy(entry => entry.Name, StringComparer.Ordinal)
        .Select(entry => $"{entry.Name} — {entry.Description}");
    return string.Join("\n", matches.DefaultIfEmpty("No matches. Try a shorter query or omit it."));
  }

  [McpServerTool(Name = "get_component", ReadOnly = true, OpenWorld = false)]
  [Description("Look up an exact TermBlade component name. Returns accepted Razor parameters, their types and the gallery demo source.")]
  public static string Get([Description("A name returned by search_components, such as Table.")] string name)
  {
    var entry = GalleryCatalog.Entries.FirstOrDefault(e => e.Name.Equals(name?.Trim(), StringComparison.OrdinalIgnoreCase))
        ?? throw new McpException("Unknown component. Use search_components to list valid names.");
    var type = typeof(Razor.Components.Text).Assembly.GetType($"TermBlade.Razor.Components.{entry.Name}", throwOnError: true)!;
    var parameters = type.GetProperties(BindingFlags.Instance | BindingFlags.Public)
        .Where(property => property.IsDefined(typeof(ParameterAttribute), inherit: true))
        .OrderBy(property => property.Name, StringComparer.Ordinal)
        .Select(property => $"{property.Name}: {TypeName(property.PropertyType)}");

    return $"""
        {type.FullName}
        {entry.Description}

        Razor parameters
        {string.Join("\n", parameters)}

        samples/TermBlade.Gallery/{entry.SourceFile}
        {entry.RazorCode}
        """;
  }

  private static string TypeName(Type type)
  {
    if (Nullable.GetUnderlyingType(type) is Type valueType) return TypeName(valueType) + "?";
    if (!type.IsGenericType) return type.Name;
    return type.Name.Split('`')[0] + "<" + string.Join(", ", type.GetGenericArguments().Select(TypeName)) + ">";
  }
}
