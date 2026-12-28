using System.Text.RegularExpressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using TermBlade.Docs.Wasm.Terminal.Previews;
using TermBlade.Gallery.Components;

namespace TermBlade.Tests;

public partial class GalleryDocumentationTests
{
  [Fact]
  public void ApiReferenceIncludesDefaultsParametersAndFailureConditions()
  {
    var html = File.ReadAllText(Path.Combine(FindRepositoryRoot(), "docs", "api.html"));
    Assert.Contains("Seconds between frame advances. Defaults to 0.08 seconds.", html);
    Assert.Contains("<code>containerSize</code> Available space in terminal cells.", html);
    Assert.Contains("<code>ArgumentOutOfRangeException</code> The value is negative or not finite.", html);
    Assert.Contains("Maximum number of data rows to display. Defaults to 20.", html);
    Assert.DoesNotContain("Gets or sets the is spinning.", html);
    Assert.DoesNotContain("The value value.", html);
    Assert.DoesNotContain("Represents struct.", html);
  }

  [Fact]
  public void ComponentsDocumentation_HasSameSamplesAsGalleryCatalog()
  {
    var documented = ReadDocumentedComponents();
    var gallery = GalleryCatalog.Entries
        .Select(entry => entry.Name)
        .Order(StringComparer.OrdinalIgnoreCase)
        .ToArray();

    Assert.Equal(gallery, documented);
  }

  [Fact]
  public void GalleryCatalog_IncludesEveryPublicRazorComponent()
  {
    var componentNames = typeof(TermBlade.Razor.Components.Table).Assembly.GetExportedTypes()
        .Where(type => type.Namespace == "TermBlade.Razor.Components" && !type.IsAbstract
            && type.Name != "_Imports" && typeof(Microsoft.AspNetCore.Components.IComponent).IsAssignableFrom(type))
        .Select(type => type.Name)
        .Order(StringComparer.OrdinalIgnoreCase)
        .ToArray();
    var gallery = GalleryCatalog.Entries
        .Select(entry => entry.Name)
        .Order(StringComparer.OrdinalIgnoreCase)
        .ToArray();

    Assert.Equal(componentNames, gallery);
  }

  [Fact]
  public async Task ComponentPreviewService_RendersEveryGallerySample()
  {
    foreach (var entry in GalleryCatalog.Entries)
    {
      var ansi = await ComponentPreviewService.RenderPreviewAsync(entry.Name);

      Assert.DoesNotContain("Unknown preview", ansi);
      var text = Regex.Replace(ansi, @"\x1b\[[\d;]*[a-zA-Z]", "");
      Assert.True(!string.IsNullOrWhiteSpace(text), $"Empty preview for {entry.Name}");
      if (entry.Name == "Table")
      {
        Assert.Contains("Package", text);
        Assert.Contains("TermBlade.Core", text);
      }
      if (entry.Name == "Text") Assert.Contains("Strikethrough", text);
    }
  }

  [Fact]
  public void EachShowcaseLinksItsOwnScreenshot()
  {
    var docs = Path.Combine(FindRepositoryRoot(), "docs");
    var html = File.ReadAllText(Path.Combine(docs, "components.html"));
    foreach (Match match in ComponentSectionRegex().Matches(html))
    {
      var component = match.Groups["name"].Value;
      var path = $"assets/components/{component}.png";
      var end = html.IndexOf("</section>", match.Index, StringComparison.Ordinal);
      Assert.Contains($"href=\"{path}\"", html[match.Index..end]);
      using var file = File.OpenRead(Path.Combine(docs, path));
      byte[] header = new byte[8];
      file.ReadExactly(header);
      Assert.Equal(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, header);
    }
  }

  [Fact]
  public void ComponentsDocumentation_ReferencesEveryGalleryDemoSource()
  {
    var root = FindRepositoryRoot();
    var componentsHtml = File.ReadAllText(Path.Combine(root, "docs", "components.html"));

    foreach (var entry in GalleryCatalog.Entries)
    {
      var fileName = Path.GetFileName(entry.SourceFile);

      var marker = $"Demo Source <small>({fileName})</small>";
      Assert.Contains(marker, componentsHtml);
      var start = componentsHtml.IndexOf("<code>", componentsHtml.IndexOf(marker, StringComparison.Ordinal), StringComparison.Ordinal);
      var end = componentsHtml.IndexOf("</code>", start, StringComparison.Ordinal);
      var source = System.Net.WebUtility.HtmlDecode(Regex.Replace(componentsHtml[(start + 6)..end], "<[^>]*>", ""));
      Assert.Equal(entry.RazorCode.TrimEnd().ReplaceLineEndings("\n"), source.ReplaceLineEndings("\n"));
    }
  }

  [Fact]
  public void GalleryCatalog_UsesEmbeddedRazorSamples()
  {
    var resourceNames = typeof(GalleryCatalog).Assembly.GetManifestResourceNames();

    foreach (var entry in GalleryCatalog.Entries)
    {
      Assert.EndsWith(".razor", entry.SourceFile, StringComparison.OrdinalIgnoreCase);
      Assert.Contains(resourceNames, resourceName => resourceName.EndsWith(
          Path.GetFileName(entry.SourceFile),
          StringComparison.OrdinalIgnoreCase));
      Assert.DoesNotContain("Source not found", entry.RazorCode);
      Assert.Contains("<", entry.RazorCode);
    }
  }

  [Fact]
  public void GalleryCatalog_ResolvesEveryPreviewFromItsEntry()
  {
    foreach (var entry in GalleryCatalog.Entries)
    {
      Assert.Equal($"{entry.Name}Demo", entry.ComponentType.Name);
      Assert.Contains("Demos", entry.ComponentType.Namespace ?? string.Empty);
      Assert.True(typeof(Microsoft.AspNetCore.Components.IComponent).IsAssignableFrom(entry.ComponentType));
    }
  }

  [Fact]
  public async Task ComponentPreviewService_RendersTallPreviewFrames()
  {
    var ansi = await ComponentPreviewService.RenderPreviewAsync("Button");
    var lineCount = ansi.Split("\r\n", StringSplitOptions.None).Length;

    Assert.True(lineCount >= 18, $"Expected a taller preview frame, got {lineCount} rows.");
  }

  [Fact]
  public void ComponentsDocumentation_DoesNotUseGroupedCoverageEntry()
  {
    var root = FindRepositoryRoot();
    var componentsHtml = File.ReadAllText(Path.Combine(root, "docs", "components.html"));
    var apiHtml = File.ReadAllText(Path.Combine(root, "docs", "api.html"));
    var groupedEntryName = string.Concat("Requested", "Components");
    var oldContainerBaseName = string.Concat("Requested", "ContainerComponentBase");
    var oldLabelBaseName = string.Concat("Requested", "LabelComponentBase");

    Assert.DoesNotContain(groupedEntryName, componentsHtml);
    Assert.DoesNotContain(groupedEntryName, apiHtml);
    Assert.DoesNotContain(oldContainerBaseName, apiHtml);
    Assert.DoesNotContain(oldLabelBaseName, apiHtml);
  }

  [Fact]
  public void ApiDocumentation_ReferencesEveryPublicPackageType()
  {
    var root = FindRepositoryRoot();
    var apiHtml = File.ReadAllText(Path.Combine(root, "docs", "api.html"));
    var assemblies = PublicPackageAssemblies();
    var publicTypes = PublicPackageTypes(assemblies).ToArray();
    var ids = Regex.Matches(apiHtml, " id=\"([^\"]+)\"").Select(match => match.Groups[1].Value).ToArray();
    Assert.Equal(ids.Length, ids.Distinct().Count());
    Assert.DoesNotContain("Executes this public operation", apiHtml);
    Assert.DoesNotContain("Gets or sets the value used by this API", apiHtml);
    Assert.Contains("GraphemeWidth", apiHtml);
    Assert.Contains("AppendMoveTo", apiHtml);

    foreach (var assembly in assemblies)
      Assert.Contains($"<h2>{assembly.GetName().Name}</h2>", apiHtml);

    foreach (var type in publicTypes)
    {
      Assert.Contains($"id=\"{HtmlId("T:" + XmlTypeName(type))}\"", apiHtml);
      Assert.Contains($">{System.Net.WebUtility.HtmlEncode(FriendlyTypeName(type))}</h3>", apiHtml);
    }

    Assert.Contains($"<strong>{publicTypes.Length}</strong> public types", apiHtml);
    Assert.Contains($"<strong>{assemblies.Length}</strong> assemblies", apiHtml);
    Assert.DoesNotContain(">_Imports</h3>", apiHtml);
  }

  [Fact]
  public void DocumentationSite_LinksApiReferenceFromMainPages()
  {
    var root = FindRepositoryRoot();
    var indexHtml = File.ReadAllText(Path.Combine(root, "docs", "index.html"));
    var componentsHtml = File.ReadAllText(Path.Combine(root, "docs", "components.html"));
    var apiHtml = File.ReadAllText(Path.Combine(root, "docs", "api.html"));

    Assert.Contains("href=\"api.html\"", indexHtml);
    Assert.Contains("href=\"api.html\"", componentsHtml);
    Assert.Contains("href=\"components.html#text\"", apiHtml);
  }

  [Fact]
  public void DocumentationSite_ProvidesLearningGuidesAndRunnableExamples()
  {
    var root = FindRepositoryRoot();
    var indexHtml = File.ReadAllText(Path.Combine(root, "docs", "index.html"));
    var learnHtml = File.ReadAllText(Path.Combine(root, "docs", "learn.html"));
    var guidesHtml = File.ReadAllText(Path.Combine(root, "docs", "guides.html"));
    var examplesHtml = File.ReadAllText(Path.Combine(root, "docs", "examples.html"));

    Assert.Contains("learn.html", indexHtml);
    Assert.Contains("guides.html", indexHtml);
    Assert.Contains("examples.html", indexHtml);
    Assert.Contains("UseTermBladeRazor&lt;Dashboard&gt;", learnHtml);
    Assert.Contains("samples/TermBlade.Razor.Samples", examplesHtml);
    Assert.Contains("TermBlade.FileManager", examplesHtml);
    Assert.Contains("TermBlade.CsvViewer", examplesHtml);
    Assert.Contains("components.html#textarea", guidesHtml);
  }

  [Fact]
  public void ComponentPreviewScript_KeepsStaticFallbackWhenWasmPreviewIsUnavailable()
  {
    var root = FindRepositoryRoot();
    var componentsHtml = File.ReadAllText(Path.Combine(root, "docs", "components.html"));
    var previewScript = File.ReadAllText(Path.Combine(root, "docs", "js", "component-previews.js"));

    Assert.Contains("js/component-previews.js?v=", componentsHtml);
    Assert.Contains("wasm/index.html", previewScript);
    Assert.Contains("if (!wasmAvailable) return;", previewScript);
  }

  [Theory]
  [InlineData(0, 5, 0, 5)]
  [InlineData(4, 5, 0, 5)]
  [InlineData(5, 5, 1, 5)]
  [InlineData(23, 5, 19, 5)]
  public void GalleryMenuWindow_KeepsSelectedEntryVisible(int selectedIndex, int capacity, int expectedStart, int expectedCount)
  {
    var window = GalleryMenuWindow.Create(GalleryCatalog.Entries.Count, selectedIndex, capacity);

    Assert.Equal(expectedStart, window.StartIndex);
    Assert.Equal(expectedCount, window.Count);
    Assert.InRange(selectedIndex, window.StartIndex, window.StartIndex + window.Count - 1);
  }

  [Fact]
  public void GalleryMenuWindow_ShowsAllEntries_WhenCapacityExceedsCatalogSize()
  {
    var window = GalleryMenuWindow.Create(GalleryCatalog.Entries.Count, selectedIndex: 23, capacity: 99);

    Assert.Equal(0, window.StartIndex);
    Assert.Equal(GalleryCatalog.Entries.Count, window.Count);
  }

  private static string[] ReadDocumentedComponents()
  {
    var root = FindRepositoryRoot();
    var componentsHtml = File.ReadAllText(Path.Combine(root, "docs", "components.html"));

    return ComponentSectionRegex()
        .Matches(componentsHtml)
        .Select(match => match.Groups["name"].Value)
        .Order(StringComparer.OrdinalIgnoreCase)
        .ToArray();
  }

  private static string FindRepositoryRoot()
  {
    var directory = AppContext.BaseDirectory;

    while (directory is not null)
    {
      if (File.Exists(Path.Combine(directory, "TermBlade.slnx")))
        return directory;

      directory = Directory.GetParent(directory)?.FullName;
    }

    throw new InvalidOperationException("Could not find repository root.");
  }

  private static Assembly[] PublicPackageAssemblies()
  {
    var sourceDirectory = Path.Combine(FindRepositoryRoot(), "src");
    var packageProjects = Directory.EnumerateFiles(sourceDirectory, "*.csproj", SearchOption.AllDirectories)
        .Where(IsPublicPackageProject)
        .ToArray();

    return packageProjects
      .Select(projectPath =>
      {
        var project = XDocument.Load(projectPath);
        var assemblyName = project.Descendants()
            .FirstOrDefault(element => element.Name.LocalName == "AssemblyName")
            ?.Value;
        assemblyName = string.IsNullOrWhiteSpace(assemblyName)
            ? Path.GetFileNameWithoutExtension(projectPath)
            : assemblyName.Trim();

        return Assembly.Load(new AssemblyName(assemblyName));
      })
      .OrderBy(assembly => assembly.GetName().Name, StringComparer.Ordinal)
      .ToArray();
  }

  private static bool IsPublicPackageProject(string projectPath)
  {
    var project = XDocument.Load(projectPath);
    var isPackable = project.Descendants()
        .Any(element => element.Name.LocalName == "IsPackable"
            && string.Equals(element.Value.Trim(), "true", StringComparison.OrdinalIgnoreCase));
    var generatesDocumentation = project.Descendants()
        .Any(element => element.Name.LocalName == "GenerateDocumentationFile"
            && string.Equals(element.Value.Trim(), "true", StringComparison.OrdinalIgnoreCase));

    return isPackable && generatesDocumentation;
  }

  private static IEnumerable<Type> PublicPackageTypes(IEnumerable<Assembly> assemblies)
  {
    return assemblies
      .SelectMany(assembly => assembly.GetExportedTypes())
      .Where(type => type.Name is not "_Imports")
      .Where(type => type.FullName is not null && !type.FullName.Contains('<'))
      .Where(type => type.GetCustomAttribute<CompilerGeneratedAttribute>() is null
        || type.Namespace?.StartsWith("System.", StringComparison.Ordinal) is not true)
      .OrderBy(type => type.FullName, StringComparer.Ordinal);
  }

  private static string FriendlyTypeName(Type type)
  {
    if (type.IsGenericType)
    {
      var name = type.Name;
      var tick = name.IndexOf('`');
      if (tick >= 0)
        name = name[..tick];

      return name + "<" + string.Join(", ", type.GetGenericArguments().Select(FriendlyTypeName)) + ">";
    }

    return type.Name.Replace('+', '.');
  }

  private static string XmlTypeName(Type type)
  {
    if (type.IsGenericType)
    {
      var definition = type.GetGenericTypeDefinition();
      return (definition.FullName ?? definition.Name).Replace('+', '.');
    }

    return (type.FullName ?? type.Name).Replace('+', '.');
  }

  private static string HtmlId(string value)
  {
    var builder = new StringBuilder();

    foreach (var character in value.ToLowerInvariant())
    {
      if (char.IsLetterOrDigit(character))
        builder.Append(character);
      else if (character is '.' or ':' or '-' or '_' or '`')
        builder.Append('-');
    }

    var id = builder.ToString().Trim('-');
    while (id.Contains("--", StringComparison.Ordinal))
      id = id.Replace("--", "-");

    if (id.Length <= 90)
      return id;

    var hash = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(value)))[..8].ToLowerInvariant();
    return id[..80].Trim('-') + "-" + hash;
  }

  [GeneratedRegex("""<section id="(?<id>[^"]+)" class="component-section feature-card">\s*<header class="component-header">.*?<h2>(?<name>[^<]+)</h2>""", RegexOptions.Singleline)]
  private static partial Regex ComponentSectionRegex();
}
